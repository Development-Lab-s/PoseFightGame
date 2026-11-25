using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.SelectScene
{
    public enum MapDifficulty { Normal, Hard }

    public sealed class DifficultySelectionScreen : MonoBehaviour
    {
        [Serializable]
        public sealed class MapOption
        {
            public MapDifficulty difficulty;
            public string title;
            public string description;
            public string tier;
            public Color accent;
            public Sprite preview;
            public GameObject selectedModel;
            public GameObject unselectedModel;
            public Collider clickArea;
            public Image pinFrame;
            public TMP_Text pinText;
        }

        [SerializeField] private Camera mapCamera;
        [SerializeField] private DragAndDropMove cameraNavigation;
        [SerializeField] private MapOption[] maps;
        [SerializeField] private Sprite selectedPin;
        [SerializeField] private Sprite unselectedPin;
        [SerializeField] private Image mapPreview;
        [SerializeField] private Image fightButton;
        [SerializeField] private TMP_Text mapName;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text tier;

        public static MapDifficulty CurrentDifficulty { get; private set; }

        private int selectedIndex;
        private bool pointerDownOnMap;
        private Vector2 pointerStart;
        private bool leaving;

        private void Awake() => Select((int)CurrentDifficulty);

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (keys?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true)
                ChangeMap(-1);
            if (keys?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true)
                ChangeMap(1);
            if (keys?.qKey.wasPressedThisFrame == true || pad?.leftShoulder.wasPressedThisFrame == true)
                Orbit(-1);
            if (keys?.eKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true)
                Orbit(1);
            if (keys?.minusKey.wasPressedThisFrame == true || pad?.leftTrigger.wasPressedThisFrame == true)
                Zoom(1);
            if (keys?.equalsKey.wasPressedThisFrame == true || pad?.rightTrigger.wasPressedThisFrame == true)
                Zoom(-1);
            if (keys?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
                StartFight();
            if (keys?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
                OpenMainMenu();

            HandleMapClick();
        }

        private void HandleMapClick()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            Vector2 point = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pointerDownOnMap = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
                pointerStart = point;
            }

            if (mouse.leftButton.isPressed && (point - pointerStart).sqrMagnitude > 36f)
                pointerDownOnMap = false;
            if (!mouse.leftButton.wasReleasedThisFrame || !pointerDownOnMap)
                return;

            pointerDownOnMap = false;
            Ray ray = mapCamera.ScreenPointToRay(point);
            float nearest = mapCamera.farClipPlane;
            int hitIndex = -1;
            for (int index = 0; index < maps.Length; index++)
            {
                if (!maps[index].clickArea.Raycast(ray, out RaycastHit hit, nearest))
                    continue;

                nearest = hit.distance;
                hitIndex = index;
            }
            if (hitIndex >= 0)
                Select(hitIndex);
        }

        public void Select(int index)
        {
            if ((uint)index >= maps.Length)
                return;

            selectedIndex = index;
            MapOption option = maps[index];
            CurrentDifficulty = option.difficulty;
            for (int slot = 0; slot < maps.Length; slot++)
            {
                MapOption map = maps[slot];
                bool selected = slot == index;
                map.selectedModel.SetActive(selected);
                map.unselectedModel.SetActive(!selected);
                map.pinFrame.sprite = selected ? selectedPin : unselectedPin;
                map.pinText.color = selected ? map.accent : new Color32(184, 197, 215, 255);
            }

            mapPreview.sprite = option.preview;
            mapName.text = option.title;
            description.text = option.description;
            tier.text = option.tier;
            tier.color = option.accent;
            fightButton.color = index == 0 ? Color.white : new Color32(222, 147, 255, 255);
        }

        public void ChangeMap(int direction)
        {
            int next = (selectedIndex + direction) % maps.Length;
            Select(next < 0 ? next + maps.Length : next);
        }

        public void Orbit(int direction) => cameraNavigation.Orbit(direction * 10f);
        public void Zoom(int direction) => cameraNavigation.Zoom(-direction * 1.5f);
        public void StartFight() => OpenScene("BattleScene");
        public void OpenMainMenu() => OpenScene("MainMenu");

        private void OpenScene(string scene)
        {
            if (leaving || !Application.CanStreamedLevelBeLoaded(scene))
                return;

            leaving = true;
            SceneManager.LoadSceneAsync(scene);
        }
    }
}
