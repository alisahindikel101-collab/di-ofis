using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Temizlik görevi: odaya saçılan çöplerin hepsi sol tıkla toplanır.
    /// </summary>
    public class CleanTask : GatherTask
    {
        protected override void OnPlaced(GameObject item)
        {
            item.GetComponent<Litter>().Collected += litter => Finish(litter.gameObject);
        }
    }
}
