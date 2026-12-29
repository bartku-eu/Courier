using Avalonia;
using Avalonia.Controls;
namespace Courier;
// Flowing grid with bounded column widths: 3 columns on wide windows, then 2 and 1 as space shrinks.
public sealed class ResponsiveGrid:Panel
{
    public double MinColumnWidth {get;set;}=270;
    public double MaxColumnWidth {get;set;}=340;
    public double ColumnSpacing {get;set;}=20;
    public double RowSpacing {get;set;}=8;
    public int MaxColumns {get;set;}=3;
    int ColumnsFor(double width)
    {
        if(double.IsInfinity(width)||width<=0)return 1;
        var cols=(int)Math.Floor((width+ColumnSpacing)/(MinColumnWidth+ColumnSpacing));
        return Math.Max(1,Math.Min(MaxColumns,cols));
    }
    double ColumnWidthFor(double width,int cols)
    {
        if(double.IsInfinity(width)||width<=0)return MaxColumnWidth;
        var available=(width-(cols-1)*ColumnSpacing)/cols;
        return Math.Min(MaxColumnWidth,Math.Max(0,available));
    }
    protected override Size MeasureOverride(Size availableSize)
    {
        var width=availableSize.Width;
        var cols=ColumnsFor(width);
        var colWidth=ColumnWidthFor(width,cols);
        double totalHeight=0;var row=0;var rowHeight=0.0;int index=0;
        foreach(var child in Children){
            if(child is not Control c)continue;
            if(index>0&&index%cols==0){totalHeight+=rowHeight+RowSpacing;row++;rowHeight=0;}
            c.Measure(new Size(colWidth,double.PositiveInfinity));
            rowHeight=Math.Max(rowHeight,c.DesiredSize.Height);
            index++;
        }
        if(index>0)totalHeight+=rowHeight;
        var totalWidth=double.IsInfinity(width)?cols*colWidth+(cols-1)*ColumnSpacing:width;
        return new Size(totalWidth,totalHeight);
    }
    protected override Size ArrangeOverride(Size finalSize)
    {
        var cols=ColumnsFor(finalSize.Width);
        var colWidth=ColumnWidthFor(finalSize.Width,cols);
        var y=0.0;var rowStart=0;var rowHeight=0.0;
        var children=new List<Control>();
        foreach(var child in Children)if(child is Control c)children.Add(c);
        for(var i=0;i<children.Count;i++){
            if(i>0&&i%cols==0){y+=rowHeight+RowSpacing;rowStart=i;rowHeight=0;}
            var c=children[i];
            rowHeight=Math.Max(rowHeight,c.DesiredSize.Height);
            var col=i-rowStart;
            c.Arrange(new Rect(col*(colWidth+ColumnSpacing),y,colWidth,c.DesiredSize.Height));
        }
        return finalSize;
    }
}
