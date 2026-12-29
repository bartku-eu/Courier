using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
namespace Courier;
// Flat, square-edged tab in the title bar. Active tabs connect to the page and carry a full-width accent underline.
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
        if(w<=1||h<=1)return;
        var rect=new Rect(0,0,w,h);
        var fill=IsActive?TabFill:IsPointerOver?HoverFill:null;
        if(fill!=null)context.DrawRectangle(fill,null,rect);
        if(IsActive&&Outline!=null){
            var pen=new Pen(Outline,1);
            var edge=new StreamGeometry();
            using(var g=edge.Open()){
                g.BeginFigure(new Point(0.5,h),false);
                g.LineTo(new Point(0.5,0.5));
                g.LineTo(new Point(w-0.5,0.5));
                g.LineTo(new Point(w-0.5,h));
                g.EndFigure(false);
            }
            context.DrawGeometry(null,pen,edge);
        }
        if(IsActive&&AccentBrush!=null)context.DrawRectangle(AccentBrush,null,new Rect(0,h-2,w,2));
        base.Render(context);
    }
}
