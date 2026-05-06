using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Centralized manager for handling action execution with queuing and priority support
/// </summary>
public class ActionManager : MonoBehaviour {

    [Header("Action Queue Settings")]
    [SerializeField] private bool enableActionQueue = true;
    [SerializeField] private int maxQueueSize = 50;

    private readonly Queue<IActionable> actionQueue = new();
    private bool isExecuting = false;
    private IActionable currentAction = null;
    private readonly HashSet<string> completedActionIds = new();
    private readonly HashSet<string> cancelledActionIds = new();
    private readonly List<IActionable> runningActions = new();

    // Events
    public event Action<IActionable> OnActionStarted;
    public event Action<IActionable> OnActionCompleted;
    public event Action<IActionable> OnActionFailed;
    public event Action OnQueueEmpty;

    /// <summary>
    /// Queue an action to be executed
    /// </summary>
    public void QueueAction(IActionable action) {
        if (action == null) return;

        if (!enableActionQueue) {
            // If queue is disabled, execute immediately
            _ = ExecuteActionImmediately(action);
            return;
        }

        if (actionQueue.Count >= maxQueueSize) {
            Debug.LogWarning($"Action queue is full ({maxQueueSize}), dropping action");
            return;
        }

        actionQueue.Enqueue(action);
        Debug.Log($"Queued action. Queue size: {actionQueue.Count}");

        // Start processing if not already running
        if (!isExecuting) {
            ProcessQueue();
        }
    }

    /// <summary>
    /// Queue actions and wait for completion.
    /// Note that these actions are queued and may not be executed immediately.
    /// </summary>
    /// <param name="actions">The actions to queue</param>
    /// <param name="timeout">The timeout in seconds. If 0 or less, wait indefinitely.</param>
    /// <returns>True if the actions completed successfully before the timeout, false otherwise</returns>
    public async Task<bool> QueueActionsAndWaitForCompletion(IActionable[] actions, float timeout = 0f) {
        // Collect all action IDs to track completion
        var actionIds = new List<string>();

        // Queue all actions for execution
        foreach (var action in actions) {
            if (action != null) {
                actionIds.Add(action.Id);
                QueueAction(action);
            }
        }

        var startTime = Time.time;

        while (!AreActionsCompleted(actionIds) && (timeout <= 0f || (Time.time - startTime) < timeout)) {
            await Task.Delay(60);
        }

        return AreActionsCompleted(actionIds);
    }

    /// <summary>
    /// Execute an action immediately, bypassing the queue
    /// </summary>
    public async Task ExecuteActionImmediately(IActionable action) {
        if (action == null) return;

        Debug.Log($"Executing action immediately: {action.GetType().Name}");
        await ExecuteAction(action);
    }

    /// <summary>
    /// Force execute an action, interrupting current action if necessary
    /// </summary>
    public async void ForceExecuteAction(IActionable action) {
        if (action == null) return;

        Debug.Log($"Force executing action: {action.GetType().Name}");

        // Stop current action if running
        if (isExecuting && currentAction != null) {
            Debug.Log("Interrupting current action for force execution");
        }

        await ExecuteAction(action);
    }

    /// <summary>
    /// Clear the action queue
    /// </summary>
    public void ClearQueue() {
        cancelledActionIds.AddRange(actionQueue.Select(a => a.Id));
        actionQueue.Clear();
    }

    public void ClearQueueAndCancelRunningActions() {
        ClearQueue();
        foreach (var action in runningActions) {
            action.Cancel();
        }
        runningActions.Clear();
    }

    /// <summary>
    /// Get current queue size
    /// </summary>
    public int GetQueueSize() {
        return actionQueue.Count;
    }

    /// <summary>
    /// Check if currently executing an action
    /// </summary>
    public bool IsExecuting() {
        return isExecuting;
    }

    /// <summary>
    /// Get the currently executing action
    /// </summary>
    public IActionable GetCurrentAction() {
        return currentAction;
    }

    /// <summary>
    /// Check if a specific action with the given ID has completed
    /// </summary>
    public bool IsActionCompleted(string actionId) {
        return completedActionIds.Contains(actionId);
    }

    /// <summary>
    /// Check if multiple actions with the given IDs have all completed or cancelled
    /// </summary>
    public bool AreActionsCompleted(IEnumerable<string> actionIds) {
        if (actionIds == null) return true;

        foreach (var id in actionIds) {
            if (!completedActionIds.Contains(id) && !cancelledActionIds.Contains(id)) {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Get all completed action IDs
    /// </summary>
    public IEnumerable<string> GetCompletedActionIds() {
        return completedActionIds.ToList();
    }

    public void ClearCompletedActionIds() {
        completedActionIds.Clear();
    }

    private async void ProcessQueue() {
        if (isExecuting) return;

        isExecuting = true;

        while (actionQueue.Count > 0) {
            currentAction = actionQueue.Dequeue();
            await ExecuteAction(currentAction);
            currentAction = null;
        }

        isExecuting = false;
        OnQueueEmpty?.Invoke();
        Debug.Log("Action queue processing completed");
    }

    private async Task ExecuteAction(IActionable action) {
        try {
            OnActionStarted?.Invoke(action);
            runningActions.Add(action);
            await action.ExecuteAsync();
            runningActions.Remove(action);

            // Mark action as completed
            completedActionIds.Add(action.Id);
            OnActionCompleted?.Invoke(action);
            Debug.Log($"Action completed: {action.GetType().Name} (ID: {action.Id})");
        } catch (Exception ex) {
            Debug.LogError($"Action failed: {action.GetType().Name} (ID: {action.Id}) - {ex.Message}");
            runningActions.Remove(action);
            OnActionFailed?.Invoke(action);
        }
    }

    /// <summary>
    /// Queue multiple actions to be executed in sequence
    /// </summary>
    public void QueueActions(params IActionable[] actions) {
        if (actions == null) return;

        foreach (var action in actions) {
            QueueAction(action);
        }
    }

    /// <summary>
    /// Queue multiple actions to be executed in sequence
    /// </summary>
    public void QueueActions(IEnumerable<IActionable> actions) {
        if (actions == null) return;

        foreach (var action in actions) {
            QueueAction(action);
        }
    }

    /// <summary>
    /// Execute multiple actions immediately in parallel
    /// </summary>
    public async void ExecuteActionsInParallel(params IActionable[] actions) {
        if (actions == null || actions.Length == 0) return;

        var tasks = new List<Task>();
        foreach (var action in actions) {
            if (action != null) {
                tasks.Add(ExecuteAction(action));
            }
        }

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Execute multiple actions immediately in sequence
    /// </summary>
    public async void ExecuteActionsImmediatelyInSequence(params IActionable[] actions) {
        if (actions == null || actions.Length == 0) return;

        foreach (var action in actions) {
            if (action != null) {
                await ExecuteAction(action);
            }
        }
    }

    #region Debug Methods

    [ContextMenu("Print Queue Status")]
    public void PrintQueueStatus() {
        Debug.Log($"ActionManager Status - Queue: {actionQueue.Count}, Executing: {isExecuting}, Current: {currentAction?.GetType().Name ?? "None"}, Completed: {completedActionIds.Count}");
    }

    [ContextMenu("Clear Queue")]
    public void ClearQueueDebug() {
        ClearQueue();
    }

    #endregion
}
