using System.Diagnostics;
namespace Courier.Core;
public enum TransferPhase { Preparing, Copying, Committing, RemovingSource }
public sealed record TransferProgress(long Bytes,long Total,TransferPhase Phase);
public enum TransferState { Queued, Running, AwaitingConflict, Completed, Skipped, Cancelled, Failed }
public sealed record TransferRequest(IFileEndpoint Source,string Path,IFileEndpoint Destination,string Folder,bool Move=false);
public sealed record TransferConflict(TransferRequest Request,string Target,bool IsDirectory);
public sealed record TransferSnapshot(Guid Id,TransferRequest Request,TransferState State,long Bytes,long Total,double BytesPerSecond,TransferPhase Phase,string? Error);
public sealed class TransferQueue:IDisposable {
 sealed class Job(TransferRequest request){public readonly Guid Id=Guid.NewGuid();public readonly TransferRequest Request=request;public readonly CancellationTokenSource Cancellation=new();public TransferState State=TransferState.Queued;public TransferProgress Progress=new(0,0,TransferPhase.Preparing);public string? Error;public long Started;public long LastNotification;}
 readonly object sync=new();readonly List<Job> jobs=new();
 readonly Func<TransferConflict,CancellationToken,Task<ConflictChoice>> conflict;
 readonly Func<TransferRequest,IProgress<TransferProgress>,CancellationToken,Task<bool>>? executor;
 Task worker=Task.CompletedTask;bool pumping,disposed;
 public event Action? Changed;
 public TransferQueue(Func<TransferConflict,CancellationToken,Task<ConflictChoice>> conflict,Func<TransferRequest,IProgress<TransferProgress>,CancellationToken,Task<bool>>? executor=null){this.conflict=conflict;this.executor=executor;}
 static bool Active(TransferState s)=>s is TransferState.Queued or TransferState.Running or TransferState.AwaitingConflict;
 public bool IsBusy{get{lock(sync)return jobs.Any(j=>Active(j.State));}}
 public bool Uses(IFileEndpoint endpoint){lock(sync)return jobs.Any(j=>Active(j.State)&&(ReferenceEquals(j.Request.Source,endpoint)||ReferenceEquals(j.Request.Destination,endpoint)));}
 public IReadOnlyList<TransferSnapshot> Snapshot(){lock(sync)return jobs.Select(j=>new TransferSnapshot(j.Id,j.Request,j.State,j.Progress.Bytes,j.Progress.Total,j.Started==0?0:j.Progress.Bytes/Math.Max(.05,Stopwatch.GetElapsedTime(j.Started).TotalSeconds),j.Progress.Phase,j.Error)).ToArray();}
 public Guid[] Enqueue(IEnumerable<TransferRequest> requests){
  var captured=requests.Select(r=>r with{Path=r.Source.NormalizePath(r.Path),Folder=r.Destination.NormalizePath(r.Folder)}).ToArray();if(captured.Length==0)return Array.Empty<Guid>();
  Guid[] ids;lock(sync){ObjectDisposedException.ThrowIf(disposed,this);if(jobs.Count(j=>Active(j.State))+captured.Length>10000)throw new IOException("Kolejka może zawierać najwyżej 10000 oczekujących elementów.");var added=captured.Select(r=>new Job(r)).ToArray();jobs.AddRange(added);ids=added.Select(j=>j.Id).ToArray();if(!pumping){pumping=true;worker=Task.Run(PumpAsync);}}
  Notify();return ids;
 }
 public void Cancel(Guid id){CancellationTokenSource? cancellation;lock(sync){var job=jobs.Find(j=>j.Id==id);if(job==null||!Active(job.State))return;if(job.State==TransferState.Queued)job.State=TransferState.Cancelled;cancellation=job.Cancellation;}try{cancellation.Cancel();}catch(ObjectDisposedException){}Notify();}
 public void CancelAll(){Job[] active;lock(sync){active=jobs.Where(j=>Active(j.State)).ToArray();foreach(var job in active)if(job.State==TransferState.Queued)job.State=TransferState.Cancelled;}foreach(var job in active)try{job.Cancellation.Cancel();}catch(ObjectDisposedException){}Notify();}
 public void ClearFinished(){lock(sync){foreach(var job in jobs.Where(j=>!Active(j.State)))job.Cancellation.Dispose();jobs.RemoveAll(j=>!Active(j.State));}Notify();}
 public bool Retry(Guid id){lock(sync){var job=jobs.Find(j=>j.Id==id);if(job==null||job.State!=TransferState.Failed)return false;ResetForRetry(job);if(!pumping){pumping=true;worker=Task.Run(PumpAsync);}}Notify();return true;}
 public int RetryFailed(){int count=0;lock(sync){foreach(var job in jobs.Where(j=>j.State==TransferState.Failed)){ResetForRetry(job);count++;}if(count>0&&!pumping){pumping=true;worker=Task.Run(PumpAsync);}}if(count>0)Notify();return count;}
 static void ResetForRetry(Job job){job.State=TransferState.Queued;job.Error=null;job.Progress=new(0,0,TransferPhase.Preparing);job.Started=0;}
 public async Task WhenIdleAsync(){while(true){Task task;lock(sync){if(!pumping)return;task=worker;}await task.ConfigureAwait(false);}}
 void Notify(){try{Changed?.Invoke();}catch{/* A UI observer must not stop the transfer worker. */}}
 sealed class Reporter(Action<TransferProgress> report):IProgress<TransferProgress>{public void Report(TransferProgress value)=>report(value);}
 async Task PumpAsync(){
  while(true){Job? job;lock(sync){job=jobs.FirstOrDefault(j=>j.State==TransferState.Queued);if(job==null){pumping=false;break;}job.State=TransferState.Running;}Notify();
   try{
    var ct=job.Cancellation.Token;ct.ThrowIfCancellationRequested();
    var progress=new Reporter(value=>{var notify=false;lock(sync){if(job.State is not (TransferState.Running or TransferState.AwaitingConflict))return;if(value.Phase==TransferPhase.Copying&&job.Started==0)job.Started=Stopwatch.GetTimestamp();notify=value.Phase!=job.Progress.Phase||Stopwatch.GetElapsedTime(job.LastNotification).TotalMilliseconds>=100;job.Progress=value;if(notify)job.LastNotification=Stopwatch.GetTimestamp();}if(notify)Notify();});
    bool copied;
    if(executor!=null)copied=await executor(job.Request,progress,ct).ConfigureAwait(false);
    else{
     var request=job.Request;var target=request.Destination.CombinePath(request.Folder,request.Source.NameOf(request.Path));var existing=await request.Destination.StatAsync(target,ct).ConfigureAwait(false);var decision=ConflictChoice.Cancel;
     var identical=false;
     if(existing!=null){var from=await request.Source.StatAsync(request.Path,ct).ConfigureAwait(false)??throw new IOException("Źródło nie istnieje.");identical=!from.IsDirectory&&!existing.IsDirectory&&!string.Equals(request.Path,target,request.Source.IsRemote?StringComparison.Ordinal:LocalFileProvider.Comparison)&&from.Size==existing.Size&&Math.Abs((from.Modified-existing.Modified).TotalSeconds)<2;if(!identical){lock(sync)job.State=TransferState.AwaitingConflict;Notify();decision=await conflict(new(request,target,from.IsDirectory||existing.IsDirectory),ct).ConfigureAwait(false);ct.ThrowIfCancellationRequested();if(decision==ConflictChoice.Cancel)throw new OperationCanceledException();lock(sync)job.State=TransferState.Running;Notify();}}
     copied=identical?false:await FileTransfer.TransferAsync(request.Source,request.Path,request.Destination,request.Folder,request.Move,decision,ct,progress).ConfigureAwait(false);
    }
    // Successful commit wins over a late cancellation request. Never label a committed file as cancelled.
    lock(sync)job.State=copied?TransferState.Completed:TransferState.Skipped;
   }catch(OperationCanceledException){lock(sync)job.State=TransferState.Cancelled;}
    catch(Exception ex){lock(sync){job.State=TransferState.Failed;job.Error=ex.Message;}}
   Notify();
  }Notify();
 }
 public void Dispose(){lock(sync)disposed=true;CancelAll();}
}
public static class TransferDropRules {
 public static bool CanCopy(IFileEndpoint source,IReadOnlyList<string> paths,IFileEndpoint destination,string folder){
  if(paths.Count==0||paths.Count>10000)return false;
  try{folder=destination.NormalizePath(folder);foreach(var path in paths){var normalized=source.NormalizePath(path);if(source.ParentPath(normalized)==null)return false;if(source.Identity!=destination.Identity)continue;var comparison=source.IsRemote?StringComparison.Ordinal:LocalFileProvider.Comparison;var target=destination.CombinePath(folder,source.NameOf(normalized));var separator=source.IsRemote?'/':Path.DirectorySeparatorChar;if(string.Equals(normalized,target,comparison)||string.Equals(normalized,folder,comparison)||folder.StartsWith(normalized.TrimEnd(separator)+separator,comparison))return false;}return true;}catch{return false;}
 }
}
