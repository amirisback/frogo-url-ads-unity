using System;
using System.Collections.Generic;

namespace Frogobox.UrlAds.Internal
{
    /// <summary>
    /// Marshals SDK callbacks cleanly onto the Unity main thread.
    /// In headless test environments (outside Unity), executes inline unless a custom dispatcher is supplied.
    /// </summary>
    public static class MainThreadDispatcher
    {
        private static readonly object QueueLock = new object();
        private static readonly Queue<Action> Queue = new Queue<Action>();

        public static Action<Action> CustomDispatcher;

        public static void Post(Action action)
        {
            if (action == null) return;

            Action<Action> custom = CustomDispatcher;
            if (custom != null)
            {
                custom(action);
                return;
            }

#if UNITY_5_3_OR_NEWER
            UnityMainThreadRunner.EnsureCreated();
            lock (QueueLock)
            {
                Queue.Enqueue(action);
            }
#else
            action();
#endif
        }

        public static int DrainPending()
        {
            List<Action> batch;
            lock (QueueLock)
            {
                if (Queue.Count == 0) return 0;
                batch = new List<Action>(Queue.Count);
                while (Queue.Count > 0)
                {
                    batch.Add(Queue.Dequeue());
                }
            }

            for (int i = 0; i < batch.Count; i++)
            {
                batch[i]();
            }
            return batch.Count;
        }

#if UNITY_5_3_OR_NEWER
        private sealed class UnityMainThreadRunner : UnityEngine.MonoBehaviour
        {
            private static UnityMainThreadRunner _instance;
            private static readonly object InitLock = new object();

            public static void EnsureCreated()
            {
                if (_instance != null) return;
                lock (InitLock)
                {
                    if (_instance != null) return;
                    if (!UnityEngine.Application.isPlaying) return;
                    UnityEngine.GameObject go = new UnityEngine.GameObject("FrogoUrlAdsMainThreadDispatcher");
                    go.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _instance = go.AddComponent<UnityMainThreadRunner>();
                }
            }

            private void Update()
            {
                DrainPending();
            }

            private void OnDestroy()
            {
                if (_instance == this)
                {
                    _instance = null;
                }
            }
        }
#endif
    }
}
