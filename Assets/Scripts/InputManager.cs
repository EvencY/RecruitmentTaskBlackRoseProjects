using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InputManager : MonoBehaviour
{
    #region Singleton

    private static InputManager _instance;

    public static InputManager Instance
    {
        get
        {
            if (_instance == null) _instance = FindFirstObjectByType<InputManager>();
            return _instance;
        }
        set => _instance = value;
    }

    #endregion

    [Header("References")] [SerializeField]
    private InventoryView inventoryView;

    [SerializeField] private PauseView pauseView;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private EnenmiesController enemiesController;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color highlightedColor = Color.red;


    private InputSystem_Actions _inputSystem;
    private float _lastNavigationTime;
    private readonly float _navigationCooldown = 0.2f;

    private int _selectedEnemyIndex;

    private readonly List<SoulEnemy> _activeEnemies = new();
    private bool _isInCombatMode;
    private int _selectedActionIndex; //0 = bow; 1 = sword
    private SoulEnemy _currentCombatEnemy;


    private void Awake()
    {
        Instance = this;

        if (mainCamera == null) Debug.LogError("Main Camera is null");
        if (inventoryView == null) Debug.LogError("Inventory View is null");
        if (pauseView == null) Debug.LogError("Pause View is null");

        _inputSystem = new InputSystem_Actions();

        SubscribeToAllEvents();
    }

    private void Start()
    {
        UpdateActiveEnemies();
        if (_activeEnemies.Count > 0)
        {
            _selectedEnemyIndex = 0;
            HighlightEnemy(_activeEnemies[_selectedEnemyIndex], true);
        }
        else
        {
            Debug.LogError("No enemies found");
        }
    }

    private void OnEnable()
    {
        //Enable player controls at the start
        EnablePlayerControls();
        GameEvents.AnyEnemySpawned += OnAnyEnemySpawned;
    }

    private void OnDisable()
    {
        DisableAllControls();
        GameEvents.AnyEnemySpawned -= OnAnyEnemySpawned;
    }

    private void OnDestroy()
    {
        UnsubscribeFromAllEvents();
    }

    #region Sub/Unsub Events

    private void SubscribeToAllEvents()
    {
        //Player events
        _inputSystem.Player.OpenInventory.performed += OnOpenInventoryPerformed;
        _inputSystem.Player.PauseGame.performed += OnPauseGamePerformed;
        _inputSystem.Player.SelectEnemy.performed += OnSelectEnemyPerformed;
        _inputSystem.Player.NavigateBetweenEnemies.performed += OnNavigateBetweenEnemiesPerformed;

        //Inventory events
        _inputSystem.Inventory.ConfirmAction.performed += OnConfirmActionPerformed;
        _inputSystem.Inventory.BackToMainView.performed += OnBackToMainViewPerformed;
        _inputSystem.Inventory.NavigateInventory.performed += OnNavigateInventoryPerformed;

        //UI events
        _inputSystem.UI.ConfirmUI.performed += OnConfirmUIPerformed;
        _inputSystem.UI.CancelUI.performed += OnCancelUIPerformed;
        _inputSystem.UI.BackToMainViewUI.performed += OnBackToMainViewUIPerformed;
        _inputSystem.UI.NavigateUI.performed += OnNavigateUIPerformed;
    }

    private void UnsubscribeFromAllEvents()
    {
        //Player events
        _inputSystem.Player.OpenInventory.performed -= OnOpenInventoryPerformed;
        _inputSystem.Player.PauseGame.performed -= OnPauseGamePerformed;
        _inputSystem.Player.SelectEnemy.performed -= OnSelectEnemyPerformed;
        _inputSystem.Player.NavigateBetweenEnemies.performed -= OnNavigateBetweenEnemiesPerformed;

        //Inventory events
        _inputSystem.Inventory.ConfirmAction.performed -= OnConfirmActionPerformed;
        _inputSystem.Inventory.BackToMainView.performed -= OnBackToMainViewPerformed;
        _inputSystem.Inventory.NavigateInventory.performed -= OnNavigateInventoryPerformed;

        //UI events
        _inputSystem.UI.ConfirmUI.performed -= OnConfirmUIPerformed;
        _inputSystem.UI.CancelUI.performed -= OnCancelUIPerformed;
        _inputSystem.UI.BackToMainViewUI.performed -= OnBackToMainViewUIPerformed;
        _inputSystem.UI.NavigateUI.performed -= OnNavigateUIPerformed;
    }

    #endregion


    #region Input Action Maps

    public void EnablePlayerControls()
    {
        DisableAllControls();
        _inputSystem.Player.Enable();

        //PrintActiveInputMaps();
    }

    public void EnableInventoryControls()
    {
        DisableAllControls();
        _inputSystem.Inventory.Enable();

        //PrintActiveInputMaps();
    }

    public void EnableUIControls()
    {
        DisableAllControls();
        _inputSystem.UI.Enable();

        //PrintActiveInputMaps();
    }

    public void DisableAllControls()
    {
        //Disable all action maps
        _inputSystem.Player.Disable();
        _inputSystem.Inventory.Disable();
        _inputSystem.UI.Disable();

        //PrintActiveInputMaps();
    }

    public void PrintActiveInputMaps()
    {
        var x = "=== Active Input Maps ===\n";
        x += $"Player: {_inputSystem.Player.enabled}\n";
        x += $"Inventory: {_inputSystem.Inventory.enabled}\n";
        x += $"UI: {_inputSystem.UI.enabled}\n";
        x += "========================";

        Debug.Log(x);
    }

    #endregion


    #region Player Controls

    private void OnOpenInventoryPerformed(InputAction.CallbackContext context)
    {
        if (GameControlller.Instance.IsPaused) return;

        if (inventoryView != null)
        {
            GUIController.Instance.InGameGUIButton_OnClick(inventoryView);
            EnableInventoryControls();
        }
        else
        {
            Debug.LogError("Inventory View is null");
        }
    }

    private void OnPauseGamePerformed(InputAction.CallbackContext context)
    {
        var isPauseViewActive = pauseView != null && pauseView.gameObject.activeInHierarchy;

        if (isPauseViewActive)
        {
            //Close Pause View
            pauseView.DisableView();
            GameControlller.Instance.IsPaused = false;
            EnablePlayerControls();
        }
        else
        {
            CloseActiveViewsExceptPause();

            if (pauseView != null)
            {
                GUIController.Instance.InGameGUIButton_OnClick(pauseView);
                EnableUIControls();
            }
            else
            {
                Debug.LogError("Pause View is null");

                //Fallback
                var currentPauseState = GameControlller.Instance.IsPaused;
                GameControlller.Instance.IsPaused = !currentPauseState;

                if (GameControlller.Instance.IsPaused)
                    EnableUIControls();
                else
                    EnablePlayerControls();
            }
        }
    }

    private void OnSelectEnemyPerformed(InputAction.CallbackContext context)
    {
        if (GameControlller.Instance.IsPaused) return;

        //Combat mode
        if (_isInCombatMode && _currentCombatEnemy != null)
        {
            if (_selectedActionIndex == 0)
                _currentCombatEnemy.Bow_OnClick();
            else
                _currentCombatEnemy.Sword_OnClick();

            ExitCombatMode();
            return;
        }

        //Enemy selection
        UpdateActiveEnemies();
        if (_selectedEnemyIndex >= 0 && _selectedEnemyIndex < _activeEnemies.Count)
        {
            var selectedEnemy = _activeEnemies[_selectedEnemyIndex];
            _currentCombatEnemy = selectedEnemy;
            _isInCombatMode = true;
            _selectedActionIndex = 0;

            selectedEnemy.Combat_OnClick();
            HighlightAction(_selectedActionIndex, true);
        }
    }

    private void UpdateActiveEnemies()
    {
        SoulEnemy previouslySelectedEnemy = null;
        if (_selectedEnemyIndex >= 0 && _selectedEnemyIndex < _activeEnemies.Count)
            previouslySelectedEnemy = _activeEnemies[_selectedEnemyIndex];

        _activeEnemies.Clear();
        var allEnemies = FindObjectsOfType<SoulEnemy>();
        foreach (var enemy in allEnemies)
            if (enemy != null && enemy.gameObject.activeInHierarchy)
                _activeEnemies.Add(enemy);

        SortActiveEnemies();

        if (previouslySelectedEnemy != null)
        {
            var newIndex = _activeEnemies.IndexOf(previouslySelectedEnemy);
            if (newIndex >= 0 && newIndex < _activeEnemies.Count)
                _selectedEnemyIndex = newIndex;
            else
                _selectedEnemyIndex = Mathf.Max(0, _activeEnemies.Count - 1);
        }

        if (_selectedEnemyIndex >= _activeEnemies.Count) _selectedEnemyIndex = Mathf.Max(0, _activeEnemies.Count - 1);
    }

    private void HighlightEnemy(SoulEnemy enemy, bool isHighlighted)
    {
        if (enemy == null) return;

        var combatButton = enemy.transform.Find("InteractionsCanvas/MainInteraction_Panel/Combat_Button");
        if (combatButton != null)
        {
            var button = combatButton.GetComponent<Button>();
            if (button != null)
            {
                var colors = button.colors;
                colors.normalColor = isHighlighted ? highlightedColor : normalColor;
                button.colors = colors;
            }
        }
        else
        {
            Debug.LogError("Combat button is null");
        }
    }

    private void HighlightAction(int actionIndex, bool isHighlighted)
    {
        if (_currentCombatEnemy == null) return;

        var buttonName = actionIndex == 0
            ? "InteractionsCanvas/Actions_Panel/Bow_Button"
            : "InteractionsCanvas/Actions_Panel/Sword_Button";
        var actionButton = _currentCombatEnemy.transform.Find(buttonName);

        if (actionButton != null)
        {
            var button = actionButton.GetComponent<Button>();
            if (button != null)
            {
                var colors = button.colors;
                colors.normalColor = isHighlighted ? highlightedColor : normalColor;
                button.colors = colors;
            }
            else
            {
                Debug.LogError("Action button is null");
            }
        }
    }

    private void OnAnyEnemySpawned()
    {
        UpdateActiveEnemies();
        for (var i = 0; i < _activeEnemies.Count; i++)
            if (_selectedEnemyIndex == i)
                HighlightEnemy(_activeEnemies[i], true);
            else
                HighlightEnemy(_activeEnemies[i], false);
    }

    private void SortActiveEnemies()
    {
        _activeEnemies.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
    }

    private void ExitCombatMode()
    {
        //Clear highlights
        HighlightAction(0, false);
        HighlightAction(1, false);

        _isInCombatMode = false;
        _currentCombatEnemy = null;

        UpdateActiveEnemies();

        if (_activeEnemies.Count > 0 && _selectedEnemyIndex < _activeEnemies.Count)
            HighlightEnemy(_activeEnemies[_selectedEnemyIndex], true);
    }

    private void OnNavigateBetweenEnemiesPerformed(InputAction.CallbackContext context)
    {
        if (GameControlller.Instance.IsPaused) return;

        var navigationInput = context.ReadValue<float>();

        var usingLeftStick = IsUsingGamepadsLeftStick();

        //Prevent fast navigation
        if (usingLeftStick && Time.unscaledTime - _lastNavigationTime < _navigationCooldown) return;

        //Combat mode
        if (_isInCombatMode && _currentCombatEnemy != null)
        {
            if (Mathf.Abs(navigationInput) > 0.5f)
            {
                _lastNavigationTime = Time.unscaledTime;
                //Clear previous highlighted action
                HighlightAction(_selectedActionIndex, false);
                _selectedActionIndex = navigationInput > 0 ? 1 : 0;

                //New highlight
                HighlightAction(_selectedActionIndex, true);
            }

            return;
        }

        //Navigate enemies
        UpdateActiveEnemies();
        if (_activeEnemies.Count == 0) return;

        if (Mathf.Abs(navigationInput) > 0.5f)
        {
            _lastNavigationTime = Time.unscaledTime;
            //Clear previous highlighted eneym
            if (_selectedEnemyIndex >= 0 && _selectedEnemyIndex < _activeEnemies.Count)
                HighlightEnemy(_activeEnemies[_selectedEnemyIndex], false);

            if (navigationInput > 0)
                _selectedEnemyIndex = Mathf.Min(_selectedEnemyIndex + 1, _activeEnemies.Count - 1);
            else
                _selectedEnemyIndex = Mathf.Max(0, _selectedEnemyIndex - 1);

            //New highlight
            HighlightEnemy(_activeEnemies[_selectedEnemyIndex], true);
        }
    }

    #endregion


    #region Inventory Controls

    private void OnConfirmActionPerformed(InputAction.CallbackContext context)
    {
        //Check for active popups first
        var activePopup = GetActivePopupView();
        if (activePopup != null)
        {
            activePopup.HandleConfirmInput();
            return;
        }

        if (inventoryView != null && inventoryView.gameObject.activeInHierarchy) inventoryView.HandleConfirmInput();
    }

    private void OnBackToMainViewPerformed(InputAction.CallbackContext context)
    {
        //Popups first
        var activePopup = GetActivePopupView();
        if (activePopup != null)
        {
            activePopup.HandleCloseInput();
            return;
        }

        //Handle inventory back input
        if (inventoryView != null && inventoryView.gameObject.activeInHierarchy) inventoryView.HandleCloseInput();
    }

    private void OnNavigateInventoryPerformed(InputAction.CallbackContext context)
    {
        var navigationInput = context.ReadValue<Vector2>();

        //Handle popup navigation
        var activePopup = GetActivePopupView();
        if (activePopup != null)
        {
            activePopup.HandleNavigationInput(navigationInput);
            return;
        }

        //If there are no popups handle normal inventory navigation
        if (inventoryView != null && inventoryView.gameObject.activeInHierarchy)
            inventoryView.HandleNavigationInput(navigationInput);
    }

    #endregion


    #region UI Controls

    private void OnConfirmUIPerformed(InputAction.CallbackContext context)
    {
        //Popups first
        var activePopups = GetActivePopupView();
        if (activePopups != null)
        {
            activePopups.HandleConfirmInput();
            return;
        }

        //Handle other UI views
        var activeView = GetActiveUIView();

        if (activeView == null)
        {
            Debug.LogError("Active view is null");
            return;
        }

        activeView.HandleConfirmInput();
    }

    private void OnCancelUIPerformed(InputAction.CallbackContext context)
    {
        //Popups first
        var activePopups = GetActivePopupView();
        if (activePopups != null)
        {
            activePopups.HandleCloseInput();
            return;
        }

        //Other UI objects
        var activeView = GetActiveUIView();

        if (activeView == null) return;

        //Check if the active view is one of those
        if (activeView is OptionsView || activeView is ReadMeView || activeView is CreditsView)
        {
            //Close current view and activate PauseView
            activeView.DisableView();

            if (pauseView != null) GUIController.Instance.InGameGUIButton_OnClick(pauseView);
        }
        else if (activeView is PauseView)
        {
            //Go back to main view
            OnBackToMainViewUIPerformed(context);
        }
        else if (activeView is InventoryView)
        {
            var view = activeView as InventoryView;
            view.HandleCloseInput();
        }
        else
        {
            Debug.LogError($"Active view of {activeView.GetType()} type is not supported by Cancel UI Action");
        }
    }

    private void OnBackToMainViewUIPerformed(InputAction.CallbackContext context)
    {
        if (pauseView != null && pauseView.gameObject.activeInHierarchy)
        {
            var backButton = pauseView.GetBackButton();
            if (backButton != null)
                backButton.onClick.Invoke();
            else
                pauseView.DisableView();
        }
    }

    private void OnNavigateUIPerformed(InputAction.CallbackContext context)
    {
        var navigationInput = context.ReadValue<Vector2>();

        //First popups
        var activePopups = GetActivePopupView();
        if (activePopups != null)
        {
            activePopups.HandleNavigationInput(navigationInput);
            return;
        }

        //Handle other UI nav
        var activeView = GetActiveUIView();
        if (activeView != null) activeView.HandleNavigationInput(navigationInput);
    }

    #endregion

    private PopUpView GetActivePopupView()
    {
        var activePopups = FindObjectsOfType<PopUpView>();
        foreach (var popup in activePopups)
            if (popup.gameObject.activeInHierarchy)
                return popup;
        return null;
    }

    private UiView GetActiveUIView()
    {
        //Priority: PauseView -> InventoryView -> Other

        if (pauseView != null && pauseView.gameObject.activeInHierarchy) return pauseView;
        if (inventoryView != null && inventoryView.gameObject.activeInHierarchy) return inventoryView;

        var activeViews = FindObjectsOfType<UiView>();
        foreach (var view in activeViews)
            if (view.gameObject.activeInHierarchy)
                return view;

        return null;
    }

    private void CloseActiveViewsExceptPause()
    {
        var activeViews = FindObjectsOfType<UiView>();
        foreach (var view in activeViews)
            if (view.gameObject.activeInHierarchy && !(view is PauseView))
                view.DisableView();

        //Close popups
        var activePopups = FindObjectsOfType<PopUpView>();
        foreach (var popup in activePopups)
            if (popup.gameObject.activeInHierarchy)
                popup.DestroyView();
    }

    private bool IsUsingGamepadsLeftStick()
    {
        var gamepad = Gamepad.current;
        var usingLeftStick = false;

        if (gamepad != null)
        {
            var leftStickValue = gamepad.leftStick.ReadValue();
            usingLeftStick = leftStickValue.magnitude > 0.5f;
        }

        return usingLeftStick;
    }
}