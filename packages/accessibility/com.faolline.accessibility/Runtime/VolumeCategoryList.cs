using System.Collections.Generic;
using UnityEngine;

namespace Faolline.Accessibility
{
    /// <summary>The categories a game offers to the player, in order: what its options screen lists.</summary>
    [CreateAssetMenu(menuName = "Faolline/Accessibility/Volume Category List", fileName = "Volumes")]
    public sealed class VolumeCategoryList : ScriptableObject
    {
        /// <summary>The categories, first shown first.</summary>
        public List<VolumeCategory> categories = new List<VolumeCategory>();
    }
}
