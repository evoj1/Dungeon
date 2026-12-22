using UnityEngine;
using UnityEngine.UI;

// Rounded fills and inlaid borders at canvas resolution, with no external UI atlas.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PanelShape : MaskableGraphic
{
    public float radius, stroke;
    public Color lower, rim;

    const int Steps = 16, Vertices = 4*(Steps+1);

    protected override void OnPopulateMesh(VertexHelper v)
    {
        v.Clear();
        Rect r = rectTransform.rect;
        if (r.width < .02f || r.height < .02f) return;
        float edge = Mathf.Min(.55f, Mathf.Min(r.width,r.height)*.2f);
        Ring(v,r,0,stroke>0?rim:color,stroke>0?rim:lower,0);
        Ring(v,r,edge,stroke>0?rim:color,stroke>0?rim:lower,1);
        if (stroke>0)
        {
            Ring(v,r,stroke,rim,rim,1);
            Ring(v,r,stroke+edge,color,lower,1);
        }
        int last = v.currentVertCount-Vertices;
        int center = v.currentVertCount;
        v.AddVert(r.center,Color.Lerp(color,lower,.5f),Vector2.zero);
        for(int i=0;i<Vertices;i++) v.AddTriangle(center,last+(i+1)%Vertices,last+i);
    }

    void Ring(VertexHelper v, Rect r, float d, Color top, Color bottom, float opacity)
    {
        int start = v.currentVertCount;
        Vector2 half = r.size*.5f;
        float rad = Mathf.Min(Mathf.Min(half.x,half.y),Mathf.Max(radius,stroke+.55f));
        for (int q=0; q<4; q++)
        {
            Vector2 loc = new Vector2((half.x-rad)*(q==0||q==3?1:-1),(half.y-rad)*(q<2?1:-1));
            for (int i=0; i<=Steps; i++)
            {
                float a = (q+(float)i/Steps)*Mathf.PI*.5f;
                Vector2 pos = r.center + loc + new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(rad-d);
                var c=Color.Lerp(bottom,top,(pos.y-r.yMin)/r.height);
                c.a*=opacity;
                v.AddVert(pos,c,Vector2.zero);
            }
        }
        if(start==0) return;
        for(int i=0;i<Vertices;i++)
        {
            int a=start+i,b=start+(i+1)%Vertices;
            v.AddTriangle(a,b,b-Vertices);
            v.AddTriangle(a,b-Vertices,a-Vertices);
        }
    }
}
