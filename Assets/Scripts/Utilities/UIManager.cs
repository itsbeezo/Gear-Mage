using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using State = GameManager.State;

// The screen module [S3]: ApplyState(state) sets every button, group, camera, and raycaster
// for that state, one line per object. GameManager calls it once per state change. Buttons
// are wired in the Inspector OnClick list to GameManager; nothing here adds listeners.
public class UIManager : MonoBehaviour
{
    public static UIManager instance { get; private set; }

    [Header("Main lobby")]
    [FormerlySerializedAs("playButton")]
    [SerializeField] private Button playTabButton;
    [FormerlySerializedAs("upgradeButton")]
    [SerializeField] private Button upgradeTabButton;
    [FormerlySerializedAs("pShopButton")]
    [SerializeField] private Button permShopTabButton;
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject upgradeMenuGroup;
    [SerializeField] private GameObject pShopGroup;

    [Header("Run screens")]
    [SerializeField] private GameObject waveShopGroup;
    [SerializeField] private GameObject levelVictoryGroup;
    [SerializeField] private GameObject defeatGroup;
    [SerializeField] private Button continueButton;
    [SerializeField] private GameObject worldCompleteGroup;

    [Header("World select (Play tab)")]
    [Tooltip("Index 0 = World 1.")]
    [SerializeField] private Button[] worldButtons = new Button[0];
    [SerializeField] private TMPro.TextMeshProUGUI selectedWorldLabel;

    //Camera Variables (temp?)
    public Camera LevelCamera;
    public Camera GearBoxCamera;
    public float smoothspeed;
    public Vector3 minPos, maxPos;

    private Physics2DRaycaster levelRaycaster;
    private Physics2DRaycaster gearBoxRaycaster;

    private void Awake()
    {
        instance = this;
        CacheRaycasters();
    }

    public void ApplyState(GameManager.State state)
    {
        // Screens and buttons: one line each, shown in the states named on that line.
        bool lobby = state is State.LobbyPlay or State.LobbyUpgrade or State.LobbyPermShop;
        SetShown(playTabButton, lobby);
        SetShown(upgradeTabButton, lobby);
        SetShown(permShopTabButton, lobby);
        SetShown(startButton, state == State.LobbyPlay);
        SetShown(upgradeMenuGroup, state == State.LobbyUpgrade);
        SetShown(pShopGroup, state == State.LobbyPermShop);
        SetShown(continueButton, state == State.PreLevel);
        SetShown(waveShopGroup, state == State.WaveShop);
        SetShown(levelVictoryGroup, state == State.LevelVictory);
        SetShown(defeatGroup, state == State.Defeat);
        SetShown(worldCompleteGroup, state == State.WorldComplete);

        // World buttons: shown on the Play tab, clickable only for unlocked worlds [R14].
        for (int i = 0; i < worldButtons.Length; i++)
        {
            SetShown(worldButtons[i], state == State.LobbyPlay);
            if (worldButtons[i] != null)
            {
                worldButtons[i].interactable = RunManager.instance == null || RunManager.instance.Progress.IsWorldUnlocked(i + 1);
            }
        }
        SetShown(selectedWorldLabel, state == State.LobbyPlay);

        if (ShopManager.instance != null)
        {
            ShopManager.instance.ApplyState(state);
        }

        // Cameras: the level camera during and right after a wave, the gearbox camera otherwise.
        bool levelView = state is State.Wave or State.WaveShop or State.LevelVictory or State.Defeat or State.WorldComplete;
        LevelCamera.enabled = levelView;
        GearBoxCamera.enabled = !levelView;

        if (levelRaycaster == null || gearBoxRaycaster == null)
        {
            CacheRaycasters();
        }
        if (levelRaycaster != null) levelRaycaster.enabled = state == State.WaveShop;
        if (gearBoxRaycaster != null) gearBoxRaycaster.enabled = state is State.LobbyPlay or State.PreLevel or State.LevelShop;

        RefreshContinueButton();
    }

    public void ShowSelectedWorld(int world)
    {
        if (selectedWorldLabel != null) selectedWorldLabel.text = "World " + world;
    }

    // Continue (PreLevel) is greyed out while the level-shop tray holds gears [G3].
    // ShopManager calls this on every tray change.
    public void RefreshContinueButton()
    {
        if (continueButton == null) return;
        continueButton.interactable = ShopManager.instance == null || ShopManager.instance.IsTrayEmpty;
    }

    //Camera Functions (temp?) || I think this is helpful and shouldn't be removed for now - Antonio
    public void SwitchCamera()
    {
        if (LevelCamera.enabled == true)
        {
            LevelCamera.enabled = false;
            GearBoxCamera.enabled = true;
            Debug.Log("Gear Camera Enabled");
        }
        else if (GearBoxCamera.enabled == true)
        {
            GearBoxCamera.enabled = false;
            LevelCamera.enabled = true;
            Debug.Log("Level Camera Enabled");
        }
    }

    private void CacheRaycasters()
    {
        if (LevelCamera != null) LevelCamera.TryGetComponent(out levelRaycaster);
        if (GearBoxCamera != null) GearBoxCamera.TryGetComponent(out gearBoxRaycaster);
    }

    private static void SetShown(Component target, bool shown)
    {
        if (target != null) target.gameObject.SetActive(shown);
    }

    private static void SetShown(GameObject target, bool shown)
    {
        if (target != null) target.SetActive(shown);
    }
}
