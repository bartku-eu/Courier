using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
namespace Courier;
// Flat tab in the title bar with 1 DIP hairline top corners; active tabs connect to the page and carry an accent underline when focused.
public sealed class FlatTabSurface:Decorator
{
    public bool IsActive {get;set;}
    public IBrush? TabFill {get;set;}
    public IBrush? HoverFill {get;set;}
    public IBrush? AccentBrush {get;set;}
    public IBrush? Outline {get;set;}
    public FlatTabSurface(){PointerEntered+=(_,_)=>InvalidateVisual();PointerExited+=(_,_)=>InvalidateVisual();}
    public override void Render(DrawingContext context)
    {
        var w=Bounds.Width;var h=Bounds.Height;
        if(w<=1||h<=1)return;
        var rect=new Rect(0,0,w,h);
        var fill=IsActive?TabFill:IsPointerOver?HoverFill:null;
        var r=Math.Min(UiTokens.TabRadius,Math.Min(w,h)/2);
        if(r<=0){
            if(fill!=null)context.DrawRectangle(fill,null,rect);
            if(IsActive&&Outline!=null)context.DrawRectangle(null,new Pen(Outline,1),new Rect(0.5,0.5,w-1,h));
        }else{
            if(fill!=null)context.DrawGeometry(fill,null,TopRoundedGeometry(w,h,r,true,0));
            if(IsActive&&Outline!=null)context.DrawGeometry(null,new Pen(Outline,1),TopRoundedGeometry(w,h,r,false,0.5));
        }
        if(IsActive&&AccentBrush!=null)context.DrawRectangle(AccentBrush,null,new Rect(0,h-2,w,2));
        base.Render(context);
    }
    static StreamGeometry TopRoundedGeometry(double w,double h,double r,bool closed,double inset)
    {
        var geometry=new StreamGeometry();
        using var g=geometry.Open();
        var left=inset;var right=w-inset;var top=inset;var bottom=h;
        g.BeginFigure(new Point(left,bottom),closed);
        g.LineTo(new Point(left,top+r));
        g.ArcTo(new Point(left+r,top),new Size(r,r),0,false,SweepDirection.Clockwise);
        g.LineTo(new Point(right-r,top));
        g.ArcTo(new Point(right,top+r),new Size(r,r),0,false,SweepDirection.Clockwise);
        g.LineTo(new Point(right,bottom));
        g.EndFigure(closed);
        return geometry;
    }
}
