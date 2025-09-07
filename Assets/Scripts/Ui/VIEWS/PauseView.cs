using UnityEngine;
using UnityEngine.UI;

public class PauseView : UiView
{
    [Header("Pause Elements")] [SerializeField]
    private Button optionsButton;

    [SerializeField] private Button readmeButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button exitButton;

    private void OnEnable()
    {
        //Set the selected button to the first one
        SelectedIndex = 0;
        UpdateSelection();
    }

    #region Override Methods

    protected override void InitializeViewElements()
    {
        Selectables.Clear();

        //Add buttons in order of their appearance
        if (BackButton != null)
            Selectables.Add(BackButton);
        else
            Debug.LogError("Resume button is not set in PauseView");
        if (optionsButton != null)
            Selectables.Add(optionsButton);
        else
            Debug.LogError("Options button is not set in PauseView");
        if (readmeButton != null)
            Selectables.Add(readmeButton);
        else
            Debug.LogError("Readme button is not set in PauseView");
        if (creditsButton != null)
            Selectables.Add(creditsButton);
        else
            Debug.LogError("Credits button is not set in PauseView");
        if (exitButton != null)
            Selectables.Add(exitButton);
        else
            Debug.LogError("Exit button is not set in PauseView");
    }

    #endregion
}