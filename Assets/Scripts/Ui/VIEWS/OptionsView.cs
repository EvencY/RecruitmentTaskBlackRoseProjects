using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class OptionsView : UiView
{
    [Header("Options Elements")] [SerializeField]
    private Toggle hdRumbleToggle;

    [SerializeField] private Toggle strongVibrationsToggle;
    [SerializeField] private Toggle superStrongVibrationsToggle;
    [SerializeField] private Toggle inverseToggle;
    [SerializeField] private Slider effectsSlider;
    [SerializeField] private Slider musicSlider;

    private void OnEnable()
    {
        //Set selected option to the first one
        SelectedIndex = 0;
        //Delay UpdateSelection() to prevent from immediate toggle state change
        StartCoroutine(DelayedUpdateSelection());
    }

    #region Override Methods

    protected override void InitializeViewElements()
    {
        Selectables.Clear();

        //Add buttons in order of their appearance
        if (hdRumbleToggle != null)
            Selectables.Add(hdRumbleToggle);
        else
            Debug.LogError("HD Rumble toggle is not set in OptionsView");

        if (strongVibrationsToggle != null)
            Selectables.Add(strongVibrationsToggle);
        else
            Debug.LogError("Strong Vibrations toggle is not set in OptionsView");

        if (superStrongVibrationsToggle != null)
            Selectables.Add(superStrongVibrationsToggle);
        else
            Debug.LogError("Super Strong Vibrations toggle is not set in OptionsView");

        if (inverseToggle != null)
            Selectables.Add(inverseToggle);
        else
            Debug.LogError("Inverse toggle is not set in OptionsView");

        if (effectsSlider != null)
            Selectables.Add(effectsSlider);
        else
            Debug.LogError("Effects slider is not set in OptionsView");

        if (musicSlider != null)
            Selectables.Add(musicSlider);
        else
            Debug.LogError("Music slider is not set in OptionsView");

        if (BackButton != null)
            Selectables.Add(BackButton);
        else
            Debug.LogError("Back button is not set in OptionsView");
    }

    //Override navigation to handle active/inactive elements
    protected override void NavigateUp()
    {
        var newIndex = SelectedIndex;
        var attempt = 0;
        var maxAttempts = Selectables.Count;

        //Get index of active and interactable object
        do
        {
            if (newIndex > 0)
                newIndex--;
            else
                newIndex = Selectables.Count - 1;

            attempt++;
        } while (attempt < maxAttempts && !IsElementActiveAndInteractable(Selectables[newIndex]));

        //Check if element at this index is active and interactable
        if (IsElementActiveAndInteractable(Selectables[newIndex])) SelectedIndex = newIndex;

        UpdateSelection();
    }

    protected override void NavigateDown()
    {
        var newIndex = SelectedIndex;
        var attempt = 0;
        var maxAttempts = Selectables.Count;

        //Get index of active and interactable object
        do
        {
            if (newIndex < Selectables.Count - 1)
                newIndex++;
            else
                newIndex = 0;

            attempt++;
        } while (attempt < maxAttempts && !IsElementActiveAndInteractable(Selectables[newIndex]));

        //Check if element at this index is active and interactable
        if (IsElementActiveAndInteractable(Selectables[newIndex])) SelectedIndex = newIndex;

        UpdateSelection();
    }

    #endregion

    private IEnumerator DelayedUpdateSelection()
    {
        yield return null;
        UpdateSelection();
    }

    protected override void UpdateSelection()
    {
        for (var i = 0; i < Selectables.Count; i++)
            if (Selectables[i] != null)
            {
                if (i == SelectedIndex)
                    if (eventSystem != null)
                        eventSystem.SetSelectedGameObject(Selectables[i].gameObject);

                UpdateSelectionVisual(Selectables[i], i);
            }
    }

    private bool IsElementActiveAndInteractable(Selectable selectable)
    {
        return selectable != null && selectable.IsActive() && selectable.interactable;
    }
}