using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
namespace Courier;
// Flat, opaque tab used in the title bar. Active tabs connect to the page surface and carry an accent underline.
public sealed class FlatTabSurface:Decorator
{
    public bool IsActive {get;init;}
    public IBrush? TabFill {get;init;}
    public IBrush? HoverFill {get;init;}
    public IBrush? AccentBrush {get;init;}
    public IBrush? Outline {get;init;}
    public FlatTabSurface(){PointerEntered+=(_,_)=>InvalidateVisual();PointerExited+=(_,_)=>InvalidateVisual();}
    public override void Render(DrawingContext context)
    {
        var w=Bounds.Width;var h=Bounds.Height;
        if(w<=2||h<=1)return;
        const double r=6;
        var shape=new StreamGeometry();
        using(var g=shape.Open()){
            g.BeginFigure(new Point(0,h),true);
            g.LineTo(new Point(0,r));
            g.CubicBezierTo(new Point(0,r-3.3),new Point(r-3.3,0),new Point(r,0));
            g.LineTo(new Point(w-r,0));
            g.CubicBezierTo(new Point(w-r+3.3,0),new Point(w,r-3.3),new Point(w,r));
            g.LineTo(new Point(w,h));
            g.EndFigure(true);
        }
        var fill=IsActive?TabFill:IsPointerOver?HoverFill:null;
        if(fill!=null)context.DrawGeometry(fill,null,shape);
        if(Outline!=null){
            // Hairline around the tab's upper corners only; the bottom stays open toward the page.
            var pen=new Pen(Outline,1);
            var edge=new StreamGeometry();
            using(var g=edge.Open()){
                g.BeginFigure(new Point(0.5,h),false);
                g.LineTo(new Point(0.5,r));
                g.CubicBezierTo(new Point(0.5,r-3.1),new Point(r-3.1,0.5),new Point(r,0.5));
                g.LineTo(new Point(w-r,0.5));
                g.CubicBezierTo(new Point(w-r+3.1,0.5),new Point(w-0.5,r-3.1),new Point(w-0.5,r));
                g.LineTo(new Point(w-0.5,h));
                g.EndFigure(false);
            }
            context.DrawGeometry(null,pen,edge);
        }
        if(IsActive&&AccentBrush!=null)context.DrawRectangle(AccentBrush,null,new Rect(8,h-2,Math.Max(0,w-16),2));
        base.Render(context);
    }
}
