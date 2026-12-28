using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealMethod
{
    [CreateAssetMenu(fileName = "CachePoseAsset", menuName = "RealMethod/Develop/CachePoseAsset", order = 1)]
    public class DefaultCachePoseAsset : CachePoseAsset
    {
        // CachePoseAsset Methods
        protected override void PostCapture(Transform t)
        {
        }
        protected override void PostGenerate(GameObject obj)
        {
        }

    }
}