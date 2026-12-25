using Courier.Core;
using Xunit;
namespace Courier.Tests;
public sealed class TransferQueueTests:IDisposable {
 readonly string root=Path.Combine(Path.GetTempPath(),"Courier-queue-"+Guid.NewGuid().ToString("N"));
 readonly LocalFileProvider local=new();
 public TransferQueueTests(){Directory.CreateDirectory(root);Directory.CreateDirectory(Path.Combine(root,"out"));}
 public void Dispose()=>Directory.Delete(root,true);
 TransferRequest Request(string name)=>new(local,Path.Combine(root,name),local,Path.Combine(root,"out"));
 static TaskCompletionSource Signal()=>new(TaskCreationOptions.RunContinuationsAsynchronously);
 static Task<ConflictChoice> Skip(TransferConflict _,CancellationToken ct)=>Task.FromResult(ConflictChoice.Skip);
 [Fact] public async Task FifoAllowsAddingWhileRunningAndNeverRunsConcurrently(){
  var started=Signal();var release=Signal();var seen=new List<string>();var concurrent=0;
  using var queue=new TransferQueue(Skip,async(r,p,ct)=>{Assert.Equal(1,Interlocked.Increment(ref concurrent));seen.Add(Path.GetFileName(r.Path));started.TrySetResult();await release.Task.WaitAsync(ct);Interlocked.Decrement(ref concurrent);return true;});
  queue.Enqueue([Request("a")]);await started.Task.WaitAsync(TimeSpan.FromSeconds(5));queue.Enqueue([Request("b"),Request("c")]);Assert.True(queue.Uses(local));release.SetResult();await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));
  Assert.Equal(new[]{"a","b","c"},seen);Assert.All(queue.Snapshot(),s=>Assert.Equal(TransferState.Completed,s.State));Assert.False(queue.Uses(local));
 }
 [Fact] public async Task CancelPendingDoesNotRunItOrCancelActiveJob(){
  var started=Signal();var release=Signal();var calls=0;
  using var queue=new TransferQueue(Skip,async(r,p,ct)=>{Interlocked.Increment(ref calls);started.TrySetResult();await release.Task.WaitAsync(ct);return true;});
  var ids=queue.Enqueue([Request("a"),Request("b")]);await started.Task.WaitAsync(TimeSpan.FromSeconds(5));queue.Cancel(ids[1]);Assert.Equal(TransferState.Running,queue.Snapshot()[0].State);release.SetResult();await queue.WhenIdleAsync();
  Assert.Equal(1,calls);Assert.Equal(TransferState.Cancelled,queue.Snapshot()[1].State);
 }
 [Fact] public async Task ActiveCancellationAndFailureContinueWithNextJob(){
  var started=Signal();var calls=0;
  using var queue=new TransferQueue(Skip,async(r,p,ct)=>{var n=Interlocked.Increment(ref calls);if(n==1){started.SetResult();await Task.Delay(Timeout.Infinite,ct);}if(n==2)throw new IOException("fixture disk error");return true;});
  var ids=queue.Enqueue([Request("cancel"),Request("fail"),Request("ok")]);await started.Task.WaitAsync(TimeSpan.FromSeconds(5));queue.Cancel(ids[0]);await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));
  Assert.Equal(new[]{TransferState.Cancelled,TransferState.Failed,TransferState.Completed},queue.Snapshot().Select(s=>s.State));Assert.Equal("fixture disk error",queue.Snapshot()[1].Error);
 }
 [Fact] public async Task CompletedCommitWinsOverLateCancellation(){
  var started=Signal();var release=Signal();using var queue=new TransferQueue(Skip,async(r,p,ct)=>{started.SetResult();await release.Task;return true;});
  var id=queue.Enqueue([Request("a")])[0];await started.Task;queue.Cancel(id);release.SetResult();await queue.WhenIdleAsync();Assert.Equal(TransferState.Completed,queue.Snapshot()[0].State);
 }
 [Fact] public async Task CancelAllThenClearDoesNotLeavePendingJobs(){
  var started=Signal();using var queue=new TransferQueue(Skip,async(r,p,ct)=>{started.TrySetResult();await Task.Delay(Timeout.Infinite,ct);return true;});
  queue.Enqueue(Enumerable.Range(0,1000).Select(i=>Request(i.ToString())));await started.Task;queue.CancelAll();await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));Assert.All(queue.Snapshot(),s=>Assert.Equal(TransferState.Cancelled,s.State));queue.ClearFinished();Assert.Empty(queue.Snapshot());
 }
 [Fact] public async Task ThousandsOfJobsFinishWithObserverFailure(){
  using var queue=new TransferQueue(Skip,(r,p,ct)=>Task.FromResult(true));queue.Changed+=()=>throw new Exception("UI observer");queue.Enqueue(Enumerable.Range(0,2000).Select(i=>Request(i.ToString())));await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(10));Assert.Equal(2000,queue.Snapshot().Count);Assert.False(queue.IsBusy);
 }
 [Fact] public async Task ConflictsAreResolvedAtExecutionTimeAndSkipPreservesTarget(){
  await File.WriteAllTextAsync(Path.Combine(root,"a"),"source");await File.WriteAllTextAsync(Path.Combine(root,"out","a"),"keep");var conflicts=0;
  using var queue=new TransferQueue((c,ct)=>{conflicts++;Assert.Equal(Path.Combine(root,"out","a"),c.Target);return Task.FromResult(ConflictChoice.Skip);});queue.Enqueue([Request("a"),Request("missing")]);await queue.WhenIdleAsync();
  Assert.Equal(1,conflicts);Assert.Equal(TransferState.Skipped,queue.Snapshot()[0].State);Assert.Equal(TransferState.Failed,queue.Snapshot()[1].State);Assert.Equal("keep",await File.ReadAllTextAsync(Path.Combine(root,"out","a")));
 }
 [Fact] public async Task CancellingConflictStopsTheJobWithoutWriting(){
  await File.WriteAllTextAsync(Path.Combine(root,"a"),"source");await File.WriteAllTextAsync(Path.Combine(root,"out","a"),"keep");var waiting=Signal();
  using var queue=new TransferQueue(async(c,ct)=>{waiting.SetResult();await Task.Delay(Timeout.Infinite,ct);return ConflictChoice.Overwrite;});var id=queue.Enqueue([Request("a")])[0];await waiting.Task.WaitAsync(TimeSpan.FromSeconds(5));Assert.Equal(TransferState.AwaitingConflict,queue.Snapshot()[0].State);queue.Cancel(id);await queue.WhenIdleAsync();Assert.Equal("keep",await File.ReadAllTextAsync(Path.Combine(root,"out","a")));
 }
 [Fact] public async Task RealDirectoryCopyReportsExactBytesAndLeavesNoStaging(){
  Directory.CreateDirectory(Path.Combine(root,"tree","nested"));await File.WriteAllBytesAsync(Path.Combine(root,"tree","a.bin"),new byte[300000]);await File.WriteAllBytesAsync(Path.Combine(root,"tree","nested","b.bin"),new byte[500000]);
  using var queue=new TransferQueue(Skip);queue.Enqueue([Request("tree")]);await queue.WhenIdleAsync();var snapshot=Assert.Single(queue.Snapshot());Assert.Equal(TransferState.Completed,snapshot.State);Assert.Equal(800000,snapshot.Total);Assert.Equal(snapshot.Total,snapshot.Bytes);Assert.True(File.Exists(Path.Combine(root,"out","tree","nested","b.bin")));Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(root,"out"),"*.partial"));
 }
 sealed class ProgressSink(Action<TransferProgress> action):IProgress<TransferProgress>{public void Report(TransferProgress value)=>action(value);}
 [Fact] public async Task CancellationDuringActualCopyPreservesExistingTargetAndCleansStaging(){
  var path=Path.Combine(root,"a");await File.WriteAllBytesAsync(path,new byte[1048576]);var target=Path.Combine(root,"out","a");await File.WriteAllTextAsync(target,"keep");using var cancellation=new CancellationTokenSource();
  await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>FileTransfer.TransferAsync(local,path,local,Path.Combine(root,"out"),false,ConflictChoice.Overwrite,cancellation.Token,new ProgressSink(p=>{if(p.Bytes>0)cancellation.Cancel();})));
  Assert.Equal("keep",await File.ReadAllTextAsync(target));Assert.Single(Directory.GetFileSystemEntries(Path.Combine(root,"out")));
 }
 [Fact] public void DropRejectsRootSelfAndDescendantsButAllowsSiblingFolder(){
  var path=Path.Combine(root,"tree");Assert.False(TransferDropRules.CanCopy(local,[path],local,root));Assert.False(TransferDropRules.CanCopy(local,[path],local,path));Assert.False(TransferDropRules.CanCopy(local,[path],local,Path.Combine(path,"child")));Assert.False(TransferDropRules.CanCopy(local,[Path.GetPathRoot(root)!],local,root));Assert.True(TransferDropRules.CanCopy(local,[path],local,Path.Combine(root,"out")));Assert.False(TransferDropRules.CanCopy(local,[],local,root));
 }
 [Fact] public void DisposedQueueRejectsNewJobs(){var queue=new TransferQueue(Skip);queue.Dispose();Assert.Throws<ObjectDisposedException>(()=>queue.Enqueue([Request("a")]));}
 [Fact] public async Task ConflictCancelIsCancelledEvenWhenSourceAndTargetAreTheSame(){
  var path=Path.Combine(root,"a");await File.WriteAllTextAsync(path,"keep");using var queue=new TransferQueue((c,ct)=>Task.FromResult(ConflictChoice.Cancel));queue.Enqueue([new(local,path,local,root)]);await queue.WhenIdleAsync();Assert.Equal(TransferState.Cancelled,queue.Snapshot()[0].State);Assert.Equal("keep",await File.ReadAllTextAsync(path));
 }
 [Fact] public async Task SecondQueuedCopyRechecksConflictAndRenames(){
  Directory.CreateDirectory(Path.Combine(root,"src1"));Directory.CreateDirectory(Path.Combine(root,"src2"));await File.WriteAllTextAsync(Path.Combine(root,"src1","a.txt"),"first");await File.WriteAllTextAsync(Path.Combine(root,"src2","a.txt"),"second-longer");var conflicts=0;using var queue=new TransferQueue((c,ct)=>{conflicts++;return Task.FromResult(ConflictChoice.Rename);});queue.Enqueue([new(local,Path.Combine(root,"src1","a.txt"),local,Path.Combine(root,"out")),new(local,Path.Combine(root,"src2","a.txt"),local,Path.Combine(root,"out"))]);await queue.WhenIdleAsync();Assert.Equal(1,conflicts);Assert.All(queue.Snapshot(),s=>Assert.Equal(TransferState.Completed,s.State));Assert.Equal("second-longer",await File.ReadAllTextAsync(Path.Combine(root,"out","a (2).txt")));
 }

 [Fact] public async Task RetryRequeuesOnlyFailedJob(){
  var attempts=0;using var queue=new TransferQueue(Skip,async(r,p,ct)=>{if(Interlocked.Increment(ref attempts)==1)throw new IOException("transient");return true;});
  var id=queue.Enqueue([Request("a")])[0];await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));Assert.Equal(TransferState.Failed,queue.Snapshot()[0].State);
  Assert.True(queue.Retry(id));await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));Assert.Equal(TransferState.Completed,queue.Snapshot()[0].State);Assert.Equal(2,attempts);Assert.False(queue.Retry(id));
 }
 [Fact] public async Task RetryFailedRestartsAllFailedJobs(){
  var attempts=0;using var queue=new TransferQueue(Skip,async(r,p,ct)=>{var n=Interlocked.Increment(ref attempts);if(n<=2)throw new IOException("transient");return true;});
  queue.Enqueue([Request("a"),Request("b")]);await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));Assert.Equal(2,queue.RetryFailed());await queue.WhenIdleAsync().WaitAsync(TimeSpan.FromSeconds(5));Assert.All(queue.Snapshot(),s=>Assert.Equal(TransferState.Completed,s.State));Assert.Equal(4,attempts);
 }
 [Fact] public async Task IdenticalFileIsSkippedWithoutConflict(){
  var path=Path.Combine(root,"same.txt");var target=Path.Combine(root,"out","same.txt");await File.WriteAllTextAsync(path,"same");await File.WriteAllTextAsync(target,"same");File.SetLastWriteTimeUtc(target,File.GetLastWriteTimeUtc(path));
  var conflicts=0;using var queue=new TransferQueue((c,ct)=>{Interlocked.Increment(ref conflicts);return Task.FromResult(ConflictChoice.Overwrite);});queue.Enqueue([Request("same.txt")]);await queue.WhenIdleAsync();Assert.Equal(0,conflicts);Assert.Equal(TransferState.Skipped,queue.Snapshot()[0].State);Assert.Equal("same",await File.ReadAllTextAsync(target));
 }
}
