using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
namespace Courier;
// The two concave feet join the active tab to the page, as in browser tabs.
public sealed class EdgeTabSurface:Decorator
{
    public bool IsActive {get;init;}
    public IBrush? TabFill {get;init;}
    public IBrush? Outline {get;init;}
    public override void Render(DrawingContext context)
    {
        var w=Bounds.Width;var h=Bounds.Height;
        if(w<=0||h<=0)return;
        var shape=new StreamGeometry();
        using(var g=shape.Open()) {
            if(IsActive){
                g.BeginFigure(new Point(-9,h),true);
                g.CubicBezierTo(new Point(-3,h),new Point(0,h-3),new Point(0,h-9));
            }else g.BeginFigure(new Point(0,h),true);
            g.LineTo(new Point(0,10));g.CubicBezierTo(new Point(0,4),new Point(4,0),new Point(10,0));
            g.LineTo(new Point(w-10,0));g.CubicBezierTo(new Point(w-4,0),new Point(w,4),new Point(w,10));
            if(IsActive){g.LineTo(new Point(w,h-9));g.CubicBezierTo(new Point(w,h-3),new Point(w+3,h),new Point(w+9,h));}
            else g.LineTo(new Point(w,h));
            g.EndFigure(true);
        }
        context.DrawGeometry(TabFill,null,shape);
        // Keep the lower edge seamless with the page rather than boxing the tab.
        base.Render(context);
    }
}
