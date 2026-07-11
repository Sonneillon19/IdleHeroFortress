using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IdleHeroFortress.UI.Notifications
{
    public sealed class NotificationQueue : MonoBehaviour
    {
        public static NotificationQueue Instance { get; private set; }

        [Header("View")]
        [SerializeField] private NotificationToastUI toastView;

        [Header("Queue")]
        [SerializeField, Min(1)] private int maximumQueuedNotifications = 20;
        [SerializeField] private bool suppressDuplicateIds = true;

        private readonly Queue<NotificationRequest> pending = new();
        private readonly HashSet<string> queuedIds = new();
        private Coroutine processRoutine;
        private string activeId;

        public int PendingCount => pending.Count;
        public bool IsPresenting => processRoutine != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public bool Enqueue(NotificationRequest request)
        {
            if (toastView == null)
            {
                Debug.LogWarning("[NotificationQueue] Toast View is not assigned.", this);
                return false;
            }

            if (suppressDuplicateIds && IsDuplicate(request.Id))
                return false;

            if (pending.Count >= maximumQueuedNotifications)
            {
                Debug.LogWarning("[NotificationQueue] Queue limit reached. Notification ignored.", this);
                return false;
            }

            pending.Enqueue(request);
            queuedIds.Add(request.Id);

            if (processRoutine == null && isActiveAndEnabled)
                processRoutine = StartCoroutine(ProcessQueue());

            return true;
        }

        public void Clear(bool hideCurrent = true)
        {
            pending.Clear();
            queuedIds.Clear();
            activeId = null;

            if (processRoutine != null)
            {
                StopCoroutine(processRoutine);
                processRoutine = null;
            }

            if (hideCurrent && toastView != null)
                toastView.HideImmediate();
        }

        private bool IsDuplicate(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            return id == activeId || queuedIds.Contains(id);
        }

        private IEnumerator ProcessQueue()
        {
            while (pending.Count > 0)
            {
                NotificationRequest request = pending.Dequeue();
                queuedIds.Remove(request.Id);
                activeId = request.Id;

                yield return toastView.Present(request);

                activeId = null;
            }

            processRoutine = null;
        }

        private void OnDisable()
        {
            Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
