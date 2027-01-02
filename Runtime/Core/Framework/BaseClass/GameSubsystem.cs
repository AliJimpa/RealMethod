using System;
using System.Collections.Generic;

namespace RealMethod
{
    public abstract class GameSubsystem : IInspectorInfo, IDisposable
    {
        public sealed class ShareData : IInspectorInfo, IDisposable
        {
            public object SyncRoot { get; } = new();
            public Dictionary<Type, WeakReference<object>> Repository { get; }
            public Dictionary<Type, List<Delegate>> Events { get; }

            public ShareData(int prewarm)
            {
                Repository = new Dictionary<Type, WeakReference<object>>(prewarm);
                Events = new Dictionary<Type, List<Delegate>>(prewarm);
            }


            // Implement IDisposable Interface
            void IDisposable.Dispose()
            {
                lock (SyncRoot)
                {
                    Repository.Clear();
                    Events.Clear();
                }
            }

#if UNITY_EDITOR
            string IInspectorInfo.GetInfo()
            {
                return $"Repository ({Repository.Count}) , Events ({Events.Count})";
            }
#endif
        }

        private static readonly object _dataLock = new();
        private static ShareData _sharedData;
        protected static ShareData Data
        {
            get
            {
                if (_sharedData == null)
                {
                    lock (_dataLock)
                    {
                        _sharedData ??= new ShareData(10);
                    }
                }
                return _sharedData;
            }
        }

        internal static void ClearSharedData()
        {
            lock (_dataLock)
            {
                if (_sharedData != null)
                {
                    ((IDisposable)_sharedData).Dispose();
                    _sharedData = null;
                }
            }
        }

#if UNITY_EDITOR
        internal static IInspectorInfo SharedInfo => _sharedData;
#endif


        internal void Setup()
        {
            OnBegin();
        }
        // Implement IDisposable Interface
        void IDisposable.Dispose()
        {
            OnEnd();
        }

        protected abstract void OnBegin();
        protected abstract void OnEnd();


#if UNITY_EDITOR
        string IInspectorInfo.GetInfo()
        {
            return GetInspectorInfor();
        }
        protected abstract string GetInspectorInfor();
#endif
    }
}