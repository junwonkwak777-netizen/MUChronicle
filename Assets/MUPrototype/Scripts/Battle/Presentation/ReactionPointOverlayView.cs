using System;
using System.Collections.Generic;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionPointOverlayView : MonoBehaviour
    {
        [SerializeField] Canvas canvas; [SerializeField] Camera worldCamera; [SerializeField] RectTransform container, listContainer; [SerializeField] ReactionPointView pointPrefab, cardPrefab;
        readonly Dictionary<string, ReactionPointView> views = new Dictionary<string, ReactionPointView>();
        readonly Dictionary<string, ReactionPointView> cards = new Dictionary<string, ReactionPointView>();
        readonly Dictionary<string, ReactionPointUIData> data = new Dictionary<string, ReactionPointUIData>();
        readonly Stack<ReactionPointView> markerPool = new Stack<ReactionPointView>();
        readonly Stack<ReactionPointView> cardPool = new Stack<ReactionPointView>();
        public event Action<string> PointClicked;
        public int MarkerCount=>views.Count;
        public int StatusCount=>cards.Count;
        public void SetPoints(IReadOnlyList<ReactionPointUIData> points)
        {
            var wanted=new HashSet<string>();
            if(points!=null)for(int i=0;i<points.Count;i++)if(points[i]!=null&&points[i].IsExposed)wanted.Add(points[i].ReactionPointId);
            ReleaseMissing(views,markerPool,wanted);ReleaseMissing(cards,cardPool,wanted);data.Clear();
            if (points == null || !pointPrefab || !container) return;
            for (int i = 0; i < points.Count; i++)
            {
                var p=points[i];if(p==null||!p.IsExposed)continue;data[p.ReactionPointId]=p;
                var marker=Acquire(views,markerPool,p.ReactionPointId,pointPrefab,container);marker.SetData(p);marker.SetSelected(p.IsSelected);
                if(listContainer){var prefab=cardPrefab?cardPrefab:pointPrefab;var card=Acquire(cards,cardPool,p.ReactionPointId,prefab,listContainer);card.SetData(p);card.SetSelected(p.IsSelected);card.transform.SetSiblingIndex(i);}
            }
        }
        ReactionPointView Acquire(Dictionary<string,ReactionPointView> active,Stack<ReactionPointView> pool,string id,ReactionPointView prefab,RectTransform parent)
        {
            if(active.TryGetValue(id,out var existing))return existing;
            var view=pool.Count>0?pool.Pop():Instantiate(prefab,parent);view.transform.SetParent(parent,false);view.gameObject.SetActive(true);
            view.Clicked+=ForwardClick;active[id]=view;return view;
        }
        void ForwardClick(string id)=>PointClicked?.Invoke(id);
        void ReleaseMissing(Dictionary<string,ReactionPointView> active,Stack<ReactionPointView> pool,HashSet<string> wanted)
        {
            var remove=new List<string>();foreach(var pair in active)if(!wanted.Contains(pair.Key))remove.Add(pair.Key);
            foreach(var id in remove){var view=active[id];view.Clicked-=ForwardClick;view.ResetForPool();view.gameObject.SetActive(false);pool.Push(view);active.Remove(id);}
        }
        public void SetSelected(string id) { foreach (var pair in views) pair.Value.SetSelected(pair.Key == id);foreach(var pair in cards)pair.Value.SetSelected(pair.Key==id); }
        public void Clear(){SetPoints(null);data.Clear();}
        public bool TryGetStatusPosition(string id,out Vector2 position){if(cards.TryGetValue(id,out var view)){position=((RectTransform)view.transform).anchoredPosition;return true;}position=default;return false;}
        void LateUpdate()
        {
            var cameraToUse = worldCamera ? worldCamera : Camera.main; if (!cameraToUse || !canvas) return;
            foreach (var pair in views)
            {
                if (!data.TryGetValue(pair.Key, out var point) || !point.AnchorTransform) continue;
                var siblings=new List<ReactionPointUIData>();foreach(var p in data.Values)if(p.AnchorTransform==point.AnchorTransform)siblings.Add(p);
                siblings.Sort((a,b)=>a.CreatedOrder.CompareTo(b.CreatedOrder));int index=siblings.FindIndex(x=>x.ReactionPointId==pair.Key);
                Vector3 projected=cameraToUse.WorldToScreenPoint(point.AnchorTransform.position);
                if(projected.z<=0){pair.Value.gameObject.SetActive(false);continue;}pair.Value.gameObject.SetActive(true);
                Vector2 screen=(Vector2)projected+CalculateMarkerOffset(point.AnchorTransform.name,index,siblings.Count);
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(container,screen,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:cameraToUse,out var local))
                {
                    var rect=container.rect;var markerRect=(RectTransform)pair.Value.transform;Vector2 half=markerRect.rect.size*.5f;
                    local.x=Mathf.Clamp(local.x,rect.xMin+half.x,rect.xMax-half.x);local.y=Mathf.Clamp(local.y,rect.yMin+half.y,rect.yMax-half.y);markerRect.anchoredPosition=local;
                }
            }
        }
        public Vector2 CalculateMarkerOffset(string anchorId,int index,int totalCount)
        {
            // Keep existing markers stable as new exposures are added:
            // first = center, second = right, third = left, then fan outward.
            if(index<=0)return Vector2.zero;
            int distance=(index+1)/2;
            float direction=index%2==1?1f:-1f;
            return new Vector2(direction*64f*distance,0f);
        }
    }
}
