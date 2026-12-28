using System;
using UnityEngine;
using Yarn.Unity;

namespace Features.Dialogue
{
    public static class YarnGameCommands
    {
        public static event Action OnTutorialRequested;

        // Dans le .yarn : <<set_portrait Agence angry>>
        [YarnCommand("set_portrait")]
        public static void SetPortrait(string characterName, string expression = "default")
        {
            UIToolkitDialoguePresenter.ActiveInstance?.SetPortraitOverride(characterName, expression);
        }

        // Dans le .yarn : <<clear_portrait>>
        [YarnCommand("clear_portrait")]
        public static void ClearPortrait()
        {
            UIToolkitDialoguePresenter.ActiveInstance?.ClearPortraitOverride();
        }

        // Dans le .yarn : <<show_tutorial>>
        [YarnCommand("show_tutorial")]
        public static void ShowTutorial()
        {
            Debug.Log("[Yarn] <<show_tutorial>> déclenché.");
            OnTutorialRequested?.Invoke();
        }
    }
}