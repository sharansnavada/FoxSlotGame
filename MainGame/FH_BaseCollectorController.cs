using System;
using UnityEngine;
namespace FH
{
    public abstract class FH_AbstractCollectorController<T> : MonoBehaviour where T : class, new()
    {
        //[SerializeField] protected int maxCollectCount;
        [SerializeField] protected string prefsSaveName;

        protected StatePrefsController<T> CollectorsState;

        //public virtual int MaxCollectCount => maxCollectCount;
        public virtual int CurrentCollectCount => 0;

        public event Action EvtCollectProgressUpdated;

        protected virtual void Start()
        {
            AbstractGameController.Instance.OnSceneLoadedEvent += OnSceneLoaded;

#if UNITY_EDITOR
            //AbstractGameController.Instance.OnSceneLoadedEvent is not invoked inside unity editor
            OnSceneLoaded();
#endif
        }

        protected virtual void OnDestroy()
        {
            if (CollectorsState != null)
                CollectorsState.OnStateChanged -= OnStateChanged;

            AbstractGameController.IfInstanceNotNull((gameController) =>
            {
                gameController.OnSceneLoadedEvent -= OnSceneLoaded;
            });
        }

        protected virtual void OnSceneLoaded()
        {
            CollectorsState = new StatePrefsController<T>(AbstractGameController.Instance, prefsSaveName);
            CollectorsState.OnStateChanged += OnStateChanged;

            OnStateChanged(CollectorsState.CurrentState);
        }

        protected abstract void OnStateChanged(T state);

        public virtual void SaveCollectorsState()
        {
        }

        public virtual int GetProgress(Vector2Int position)
        {
            return 0;
        }

        public virtual void SetProgress(Vector2Int position, int value)
        {
        }

        public virtual void ProcessCollect(Action onFinishedCollection)
        {
        }

        protected void InvokeProgressUpdatedEvent()
        {
            EvtCollectProgressUpdated?.Invoke();
        }
    }
}
