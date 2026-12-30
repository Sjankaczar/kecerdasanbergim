using UnityEngine;

namespace MonsterConqueror.PCG
{
    // The arena prefab is also the spawn marker for the Queen.
    public sealed class LoveBombCourt : MonoBehaviour
    {
        public static void Build(VillageData village, WorldFeatures features, float[,] heights,
            WorldConfig world, LoveBombBiomeConfig art, Transform parent)
        {
            float tile = world.tileSize;
            Vector2 center = village.center;
            float radius = village.radius * tile;
            float scale = Mathf.Min(1f, radius / 13.5f, tile * world.buildingMinDistance / 5.25f);
            Vector3 Position(Vector2 offset)
            {
                Vector2 cell = center + offset / tile;
                return new Vector3(cell.x * tile, HeightmapGenerator.GetInterpolatedHeight(heights, cell.x, cell.y), cell.y * tile);
            }
            void Place(GameObject prefab, Vector2 offset, float angle, float size = 1f)
            {
                if (!prefab) return;
                var obj = Instantiate(prefab, Position(offset), Quaternion.Euler(0,angle,0),parent);
                obj.transform.localScale *= size;
            }
            float Angle(Vector2 dir) => Mathf.Atan2(dir.x,dir.y) * Mathf.Rad2Deg;
            Vector2 Direction(float degrees) => new Vector2(Mathf.Sin(degrees*Mathf.Deg2Rad),Mathf.Cos(degrees*Mathf.Deg2Rad));

            // Follow each connecting road from the village center to the gate circle.
            var roads = new System.Collections.Generic.List<Vector2>();
            float gateRadius = radius * .87f;
            foreach (var line in features.roadPolylines)
            {
                if (line.Count < 2) continue;
                bool reverse = (line[^1]-center).sqrMagnitude < (line[0]-center).sqrMagnitude;
                Vector2 previous = ((reverse ? line[^1] : line[0])-center)*tile;
                if (previous.magnitude > tile) continue;
                for (int i=1;i<line.Count;i++)
                {
                    Vector2 point = (line[reverse ? line.Count-1-i : i]-center)*tile;
                    if (point.magnitude >= gateRadius)
                    {
                        Vector2 delta = point-previous;
                        float dot = Vector2.Dot(previous,delta);
                        float t = (Mathf.Sqrt(dot*dot + delta.sqrMagnitude *
                            (gateRadius*gateRadius-previous.sqrMagnitude))-dot)/delta.sqrMagnitude;
                        Vector2 direction = (previous+t*delta).normalized;
                        if (!roads.Exists(r => Vector2.Angle(r,direction)<28f)) roads.Add(direction);
                        break;
                    }
                    previous=point;
                }
            }
            if (roads.Count==0) roads.Add(Vector2.down);
            Vector2 approach=roads[0];
            float entry=Angle(approach);
            Place(art.arena,Vector2.zero,entry,scale);
            Place(art.petals,Vector2.zero,entry,scale);


            void Path(Vector2 dir,float end)
            {
                float start = 5.5f * scale;
                int count = Mathf.CeilToInt((end-start)/(0.9f*scale));
                for (int i=0;i<count;i++)
                    Place(art.paving,dir*Mathf.Lerp(start,end,(i+0.5f)/count),Angle(dir),scale);
            }
            foreach (var road in roads)
            {
                Place(art.heartGate,road*gateRadius,Angle(road),scale);
                Path(road,gateRadius+.45f*scale);
            }

            // Reserve the sightline from the main arch to the palace. Keep other roads open.
            var plots = new System.Collections.Generic.List<Vector2>();
            float ring = radius*.77f;
            for(int k=0;k<village.buildingPositions.Count;k++)
            {
                float best=float.NegativeInfinity;
                Vector2 selected=default;
                for(int j=0;j<180;j++)
                {
                    Vector2 dir=Direction(entry+180+j*2);
                    if (roads.Exists(r=>Vector2.Angle(r,dir)<34f)) continue;
                    float clearance=180f;
                    foreach(var existing in plots)
                        clearance=Mathf.Min(clearance,Vector2.Angle(existing,dir));
                    if (clearance<32f) continue;
                    float score=k==0 ? Vector2.Dot(-approach,dir) : clearance;
                    if(score>best){best=score;selected=dir*ring;}
                }
                if(best==float.NegativeInfinity) break;
                plots.Add(selected);
            }
            village.buildingPositions.Clear();
            foreach(var plot in plots)
                village.buildingPositions.Add(Vector2Int.RoundToInt(center+plot/tile));
            for (int i=0;i<plots.Count;i++)
            {
                Vector2 plot=plots[i], dir=plot.normalized, side=new Vector2(dir.y,-dir.x);
                float facing=Angle(-dir);
                bool garden=i==1 && plots.Count>=3;
                GameObject prefab = i==0 ? art.palace : garden ? art.fountain : art.cottagePrefab;
                Place(prefab,plot,facing,scale*(i>0 && !garden ? 0.8f : 1f));
                Path(dir,plot.magnitude-(i==0 ? 1.58f : garden ? 1.3f : 2f)*scale);
                if (garden)
                {
                    for (int s=-1;s<=1;s+=2)
                        Place(art.bench,plot+side*(s*2f*scale),facing+90*s,scale);
                }
                Vector2 front = plot-dir*(2.45f*scale);
                for (int s=-1;s<=1;s+=2)
                    Place(i==0 ? art.crystal : art.lantern,front+side*(s*1.55f*scale),facing,scale);
            }
        }
    }
}
