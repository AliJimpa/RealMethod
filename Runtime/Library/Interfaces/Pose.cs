using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RealMethod
{
    public interface IPoseAsset : IAsset
    {
        int Count { get; }
        bool IsValid { get; }
        IReadOnlyList<Pose> Poses { get; }
        IReadOnlyList<IList> GetCollections();
        void Clear();
    }
    public interface IPoseGenerate : IPoseAsset
    {
        GameObject Generate(Transform parent);
    }
    public interface IPoseCapture : IPoseAsset
    {
        void Capture(GameObject root);
    }

    // public interface IPoseReader : IPoseAsset
    // {
    //     IReadOnlyList<int> ParentIndexes { get; }
    //   
    //    

    //     int[] GetIndexesByLayer(int targetLayer);
    //     int[] GetIndexesByTag(int targetTag);

    //     CachePose GetPose(int index);
    //     CachePose GetParentPose(int index);
    //     CachePose[] GetChildPoses(int parentIndex);
    //     CachePose[] GetSiblings(int index);
    //     CachePose GetRootPose();

    //     int GetParentIndex(int index);
    //     int[] GetChildIndexes(int parentIndex);
    //     int[] GetRootIndexes();

    //     int GetTag(int index);
    //     string GetTagName(int index);
    //     int GetLayer(int index);

    //     string GetName(int index);
    //     string GetPath(int index);

    //     int GetDepth(int index);
    // }
    // public interface IPoseWriter : IPoseAsset
    // {
    //     void SetPose(int index, CachePose pose);
    //     void SetParentIndex(int index, int parentIndex);

    //     void SetTag(int index, int tag);
    //     void SetLayer(int index, int layer);

    //     void SetName(int index, string name);

    //     void AddPose(
    //         string name,
    //         TransformData pose,
    //         int parentIndex,
    //         int tag,
    //         int layer);

    //     void RemovePose(int index);
    // }

}