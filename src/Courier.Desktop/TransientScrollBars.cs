using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
namespace Courier;
public sealed class TransientScrollBars
{
    readonly Window window;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(100)};
    readonly HashSet<ScrollBar> initialized=new();
    readonly Dictionary<ScrollBar,DateTime> scrolling=new();
    Point? pointer;
    public TransientScrollBars(Window owner)
    {
        window=owner;
        owner.PointerMoved+=(_,e)=>{pointer=e.GetPosition(owner);Update();};
        owner.PointerExited+=(_,_)=>{pointer=null;Update();};
        owner.AddHandler(InputElement.PointerWheelChangedEvent,(_,e)=>{
            TouchScroll(e.Source as Visual);
        },RoutingStrategies.Tunnel,true);
        // Touch scrolling does not raise wheel events; keep the transient bars visible while a viewer scrolls.
        owner.AddHandler(ScrollViewer.ScrollChangedEvent,(_,e)=>{
            TouchScroll(e.Source as Visual);
        },RoutingStrategies.Tunnel,true);
        timer.Tick+=(_,_)=>Update();owner.Opened+=(_,_)=>timer.Start();owner.Closed+=(_,_)=>{timer.Stop();initialized.Clear();scrolling.Clear();};
    }
    void TouchScroll(Visual? source)
    {
        var viewer=(source)?.GetSelfAndVisualAncestors().OfType<ScrollViewer>().FirstOrDefault() ?? source as ScrollViewer;
        if(viewer==null)return;
        foreach(var bar in viewer.GetVisualDescendants().OfType<ScrollBar>())scrolling[bar]=DateTime.UtcNow.AddMilliseconds(950);
        Update();
    }
    void Update()
    {
        var bars=window.GetVisualDescendants().OfType<ScrollBar>().ToArray();
        initialized.RemoveWhere(b=>!bars.Contains(b));
        foreach(var old in scrolling.Keys.Where(b=>!bars.Contains(b)).ToArray())scrolling.Remove(old);
        foreach(var bar in bars){
            if(initialized.Add(bar))bar.Transitions=new Transitions{new DoubleTransition{Property=Visual.OpacityProperty,Duration=TimeSpan.FromMilliseconds(160)}};
            var origin=bar.TranslatePoint(default,window);
            var near=pointer is {} p&&origin is {} o&&new Rect(o,bar.Bounds.Size).Inflate(10).Contains(p);
            bar.Opacity=near||scrolling.GetValueOrDefault(bar)>DateTime.UtcNow||bar.IsPointerOver?1:0;
        }
    }
}
