// ============ Bridge/DialogueRunner.cs ============
using Ink.Runtime;
using System;
using System.Collections;
using UnityEngine;

public class DialogueRunner : MonoBehaviour
{
    public static DialogueRunner Instance;

    void Awake() => Instance = this;

    public void Run(Story story, Action onEnd)
        => StartCoroutine(RunRoutine(story, onEnd));

  private IEnumerator RunRoutine(Story story, Action onEnd)
    {
        SpeakerInputLock.Lock();
        DialogueUI.Instance?.SetVisible(true);

        var pendingEndActions = new System.Collections.Generic.List<string>();

        while (story.canContinue || story.currentChoices.Count > 0)
        {
            if (story.canContinue)
            {
                string line = story.Continue().Trim();
                CollectActionTags(story.currentTags, pendingEndActions);
                if (string.IsNullOrEmpty(line)) continue;

                // if there have choice follow, then don't have to waith player click, just show the choice
                bool choicesFollow = !story.canContinue && story.currentChoices.Count > 0;
                yield return DialogueUI.Instance.ShowLine(line, story.currentTags, !choicesFollow);
            }
            else
            {
                int picked = -1;
                yield return DialogueUI.Instance.ShowChoices(story.currentChoices, i => picked = i);
                story.ChooseChoiceIndex(picked);
            }
        }

        DialogueUI.Instance?.SetVisible(false);
        SpeakerInputLock.Unlock();

        onEnd?.Invoke();
        ExecuteEndActions(pendingEndActions);
    }

    private void CollectActionTags(
        System.Collections.Generic.List<string> tags,
        System.Collections.Generic.List<string> pendingActions)
    {
        if (tags == null) return;
        foreach (var t in tags)
        {
            string trim = t.Trim();
            if (trim.StartsWith("action:"))
            {
                string action = trim.Substring("action:".Length).Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(action))
                    pendingActions.Add(action);
            }
        }
    }

    private void ExecuteEndActions(System.Collections.Generic.List<string> actions)
    {
        if (actions == null) return;
        foreach (var action in actions)
        {
            if (action == "show_notebook_button")
                UIController.Instance?.ShowNotebookButton(true);
            else if (action == "open_notebook")
                UIController.Instance?.OpenNote();
        }
    }
}