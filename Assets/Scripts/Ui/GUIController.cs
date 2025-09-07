using UnityEditor;
using UnityEngine;

public class GUIController : MonoBehaviour
{
    #region singleton

    public static GUIController Instance;

    private void Awake()
    {
        DisableOnStartObject.SetActive(false);
        Instance = this;
    }

    #endregion

    [SerializeField] private GameObject DisableOnStartObject;
    [SerializeField] private RectTransform ViewsParent;
    [SerializeField] private GameObject InGameGuiObject;
    [SerializeField] private PopUpView PopUp;
    [SerializeField] private PopUpScreenBlocker ScreenBlocker;
    [SerializeField] private InputManager inputManager;

    private void Start()
    {
        if (ScreenBlocker) ScreenBlocker.InitBlocker();

        if (inputManager == null) Debug.LogError("Input Manager is null");
    }

    private void ActiveInGameGUI(bool active)
    {
        InGameGuiObject.SetActive(active);
    }

    public void ShowPopUpMessage(PopUpInformation popUpInfo)
    {
        var newPopUp = Instantiate(PopUp, ViewsParent);
        newPopUp.ActivePopUpView(popUpInfo);

        //Switch to UI controls when popup is shown
        if (inputManager != null) inputManager.EnableUIControls();
    }

    public void ActiveScreenBlocker(bool active, PopUpView popUpView)
    {
        if (active) ScreenBlocker.AddPopUpView(popUpView);
        else ScreenBlocker.RemovePopUpView(popUpView);
    }


    #region IN GAME GUI Clicks

    public void InGameGUIButton_OnClick(UiView viewToActive)
    {
        viewToActive.ActiveView(() =>
        {
            ActiveInGameGUI(true);

            //Return to player controls when closing view
            if (inputManager != null) inputManager.EnablePlayerControls();
        });

        ActiveInGameGUI(false);
        GameControlller.Instance.IsPaused = true;

        //Switch to UI controls when opening a view
        //if (inputManager != null) inputManager.EnableInventoryControls();
        if (inputManager != null)
        {
            if (viewToActive is InventoryView)
                inputManager.EnableInventoryControls();
            else
                inputManager.EnableUIControls();
        }
    }

    public void ButtonQuit()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#endif

        Application.Quit();
    }

    #endregion
}