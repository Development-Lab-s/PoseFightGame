using System.Collections;
using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using Mori.PoseDetection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialSession : MonoBehaviour
    {
        [SerializeField] private TutorialCoach _coach;
        [SerializeField] private PoseDetectionRunner _runner;
        [SerializeField] private GameObject _preview;
        [SerializeField] private Image _fade;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _primary, _secondary;
        private TutorialUIPreview _ui;
        private SpeechBubble _bubble;
        private Camera _camera;
        private bool _live, _allowJab, _choice, _skipped;
        private int _answer;
        private float _unlock, _nextRep;
        private PoseAction _expected;

        private void Awake()
        {
            _ui = FindFirstObjectByType<TutorialUIPreview>();
            _ui.enabled = false;
            _ui.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var border = _primary.gameObject.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = Color.black;
            border.effectDistance = new Vector2(4, -4);
            _ui.Open(0);
            _ui.Card.transform.Find("Card/Footer").gameObject.SetActive(false);
            _ui.Rules.transform.Find("Card/Footer").gameObject.SetActive(false);
            _ui.Clear.transform.Find("Hint").gameObject.SetActive(false);
            foreach (var bubble in FindObjectsByType<SpeechBubble>(FindObjectsSortMode.None))
            {
                if (bubble.name == "Coach Bubble") _bubble = bubble;
                bubble.Hide();
            }
            _camera = Camera.main;
            _primary.onClick.AddListener(() => Answer(1));
            _secondary.onClick.AddListener(() => Answer(2));
            if (!EventSystem.current)
                new GameObject("Tutorial Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            _runner.Catalog.PoseRecognized += Recognized;
            Show();
        }

        private void OnDestroy()
        {
            if (!_runner) return;
            _runner.Catalog.PoseRecognized -= Recognized;

        }

        private IEnumerator Start()
        {
            var bench = GameObject.Find("RubberBench").GetComponent<Renderer>().bounds;
            _coach.Seat(bench);
            _coach.PrepareDemo(_ui);
            Vector3 seat = _coach.transform.position;
            _camera.fieldOfView = 49f;
            Frame(seat + new Vector3(2.65f, 1.34f, .42f), seat + Vector3.up * 1.12f);
            yield return Fade(1, 0);
            yield return Say("어서 와! 오늘 네 훈련을 맡은\n트레이너 진이야. 반가워!");
            yield return Say("화면 속 네 움직임으로 플레이해.\n먼저 카메라를 준비해 볼까?");
            yield return CameraSetup();
            yield return Say(_live ? "좋아, 기준선이 보이지?\n링으로 가자. 날 따라와!" :
                "카메라 없이도 시범을 볼 수 있어.\n같이 링으로 가자!");
            yield return ToRing(seat);
            yield return Say("이제 나와 일대일이야.\n내 시범을 보고 따라 해 봐!");
            MoveCategory? previous = null;
            foreach (var move in _ui.Moves)
            {
                if (move.category != previous)
                {
                    if (move.category == MoveCategory.Defense)
                        yield return Say("이젠 내가 공격할게.\n빨간 구역을 피해 움직여 봐!");
                    _ui.Banner.Play(move.category);
                    while (_ui.Banner.gameObject.activeSelf) yield return null;
                }
                previous = move.category;
                yield return Lesson(move);
            }
            yield return Say("실전에서는 음악에 맞춰 움직여.\n신호가 딱 맞을 때가 가장 좋아!");
            _ui.Rules.Show();
            yield return Next();
            _ui.Rules.Hide();
            yield return Say("메인 화면에선 양손을 턱까지 들고\n1초간 기다린 뒤 잽으로 시작해.");
            yield return Say("스테이지 선택 화면에서 팔을\n좌우로 휘저으면 맵이 바뀌어.");
            yield return Say("스테이지 번호와 최고 기록을 보고\n마음에 드는 맵에서 잽으로 결정해!");
            yield return Say("키보드라면 좌우 방향키로 고르고\nEnter로 시작할 수도 있어.");
            yield return Say("곡이 끝나면 점수와 등급을 확인해.\n최고 기록은 자동으로 저장돼.");
            yield return Finish();
        }



        private IEnumerator CameraSetup()
        {
            while (true)
            {
                _bubble.Say("카메라 사용에 동의하십니까?");
                Show("게임 중 카메라로 자세를 인식하고 내 모습을 화면에 표시합니다.", "동의  [Y]", "카메라 없이 보기  [N]");
                yield return WaitAnswer();
                _bubble.Hide();
                if (_answer == 2) yield break;
                Show("카메라 연결 중…");
#if UNITY_ANDROID && !UNITY_EDITOR
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
                {
                    var permission = new UnityEngine.Android.PermissionCallbacks();
                    bool done = false;
                    permission.PermissionGranted += _ => done = true;
                    permission.PermissionDenied += _ => done = true;
                    UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, permission);
                    while (!done) yield return null;
                }
                bool authorized = UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera);
#else
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
                bool authorized = Application.HasUserAuthorization(UserAuthorization.WebCam);
#endif
                if (authorized && WebCamTexture.devices.Length > 0)
                {
                    _runner.gameObject.SetActive(true);
                    if (_runner.Cam && !_runner.Cam.isPlaying) _runner.Cam.Play();
                    float timeout = Time.unscaledTime + 8f;
                    while (Time.unscaledTime < timeout)
                    {
                        yield return null;
                        if (!_runner.Cam || !_runner.Cam.isPlaying || _runner.Cam.width <= 16) continue;
                        _runner.Catalog.Recalibrate();
                        _preview.SetActive(true);
                        _live = true;
                        break;
                    }
                }
                if (_live)
                {
                    _bubble.Say("얼굴과 양손이 다 보이게 서서\n두 주먹을 턱 높이로 올려 봐.");
                    Show("자세 보정", null, "시범만 보기  [N]");
                    while (!_runner.Catalog.IsCalibrated && _answer == 0)
                    {
                        _status.text = !_runner.Latest.HasPerson ? "화면 중앙에 서 주세요." :
                            $"두 손을 올리고 1초간 유지   {Mathf.RoundToInt(_runner.Catalog.CalibrateProgress * 100)}%";
                        yield return null;
                    }
                    _bubble.Hide();
                    if (_answer == 0) { Show(); yield break; }
                }
                StopCamera();
                if (_answer == 2) yield break;
                Show("카메라를 열 수 없어요. 장치 연결과 카메라 권한을 확인해 주세요.", "다시 시도  [Y]", "시범만 보기  [N]");
                yield return WaitAnswer();
                if (_answer == 2) yield break;
            }
        }

        private void StopCamera()
        {
            _live = false;
            _preview.SetActive(false);
            if (_runner.Cam) _runner.Cam.Stop();
            _runner.gameObject.SetActive(false);
        }

        private IEnumerator ToRing(Vector3 seat)
        {
            Transform actor = _coach.transform;
            Vector3 from = _camera.transform.position;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.15f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                actor.position = seat + Vector3.right * (.44f * k);
                _coach.Rise(t);
                Frame(from + Vector3.up * (.28f * k), actor.position + Vector3.up * 1.12f);
                yield return null;
            }
            // Follow the open aisle along the east ropes, then cut across the ropes under black.
            Vector3 start = seat + Vector3.right * .44f;
            Vector3 end = new(3.2f, start.y, 2.15f);
            Vector3 eye = _camera.transform.position;
            Vector3 direction = (end - start).normalized;
            for (float t = 0; t < 3.05f; t += Time.unscaledDeltaTime)
            {
                float turn = Mathf.SmoothStep(0, 1, t / .76f);
                actor.position = Vector3.Lerp(start, end, (t - .65f) / 2.4f);
                actor.rotation = Quaternion.Slerp(Quaternion.LookRotation(Vector3.right), Quaternion.LookRotation(direction), turn);
                _coach.Walk(t);
                Vector3 follow = actor.position + new Vector3(1.3f, 1.62f, -2.35f);
                Frame(Vector3.Lerp(eye, follow, Mathf.SmoothStep(0, 1, t / 1.15f)), actor.position + Vector3.up * 1.15f);
                yield return null;
            }
            yield return Fade(0, 1);
            Transform partner = GameObject.Find("Partner Start").transform;
            _coach.FacePlayer(partner);
            _camera.fieldOfView = 54f;
            Frame(GameObject.Find("Player Start").transform.position + Vector3.up * 1.53f, partner.position + Vector3.up * 1.35f);
            yield return Fade(1, 0);
        }

        private void Frame(Vector3 eye, Vector3 aim)
        {
            _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
        }

        private IEnumerator Fade(float start, float end)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .48f)
            {
                _fade.color = new Color(0, 0, 0, Mathf.SmoothStep(start, end, t));
                yield return null;
            }
            _fade.color = new Color(0, 0, 0, end);
        }

        private IEnumerator Lesson(TutorialMoveSO move)
        {
            _coach.Demonstrate(move.pose);
            _ui.Card.Open(move, System.Array.IndexOf(_ui.Moves, move) + 1, _ui.Moves.Length);
            yield return Next();
            _ui.Card.Hide();
            _coach.Demonstrate(move.pose);
            _ui.Practice.Begin(move, 3);
            if (_live)
            {
                _expected = Accepted(move.pose);
                _nextRep = Time.unscaledTime + .55f;
                Show("동작을 세 번 해 보세요. 매번 기본 자세로 돌아오세요.", null, "건너뛰기  [N]");
                while (!_ui.Practice.IsDone && _answer == 0) yield return null;
                _expected = PoseAction.None;
                if (!_ui.Practice.IsDone) _skipped = true;
                else yield return new WaitForSecondsRealtime(.8f);
                Show();
            }
            else
            {
                _ui.Practice.SetDemo();
                yield return Next();
            }
            _coach.Rest();
            _ui.Practice.Hide();
        }

        internal static PoseAction Accepted(PoseAction pose) => pose switch
        {
            PoseAction.LeftPunch => pose | PoseAction.RightPunch,
            PoseAction.LeftHook => pose | PoseAction.RightHook,
            PoseAction.LeftUppercut => pose | PoseAction.RightUppercut,
            _ => pose
        };

        private void Recognized(PoseAction pose)
        {
            if (_allowJab && (pose & (PoseAction.LeftPunch | PoseAction.RightPunch)) != 0)
            {
                if (_bubble.gameObject.activeSelf) _bubble.CompleteLine();
                Answer(1);
                return;
            }
            if (_expected == PoseAction.None || Time.unscaledTime < _nextRep) return;
            bool hit = (_expected & pose) != 0;
            _ui.Practice.Report(hit);
            if (hit) _nextRep = Time.unscaledTime + .48f;
        }

        private IEnumerator Finish()
        {
            while (true)
            {
                _ui.Clear.Open(_ui.Moves, _skipped || !_live);
                if (_live)
                {
                    Show("잽 또는 Enter로 스테이지 선택", "스테이지 선택", null, true);
                    yield return WaitAnswer();
                    PlayerPrefs.SetInt(TutorialEntry.Completed, 1);
                    PlayerPrefs.Save();
                    yield return Fade(0, 1);
                    StopCamera();
                    SceneManager.LoadScene("SelectScene");
                    yield break;
                }
                Show("스테이지 선택과 실전에는 카메라가 필요합니다.", "카메라 설정  [Y]", "다시 보기  [N]");
                yield return WaitAnswer();
                _ui.Clear.Hide();
                if (_answer == 2)
                {
                    foreach (var move in _ui.Moves) yield return Lesson(move);
                    continue;
                }
                _skipped = true;
                yield return CameraSetup();
            }
        }

        private void LateUpdate()
        {
            if (_bubble.gameObject.activeSelf) _bubble.transform.position = _coach.Crown;
        }

        private IEnumerator Say(string line)
        {
            _bubble.Say(line);
            do
            {
                yield return Next();
                if (!_bubble.IsTyping) break;
                _bubble.CompleteLine();
            } while (true);
            _bubble.Hide();
        }

        private IEnumerator Next()
        {
            Show(null, _live ? "다음   잽 / Space" : "다음   Space", null, true);
            yield return WaitAnswer();
        }

        private void Show(string message = null, string primary = null, string secondary = null, bool advance = false)
        {
            _answer = 0;
            _unlock = Time.unscaledTime + .25f;
            _allowJab = advance && _live;
            _choice = !advance;
            _status.transform.parent.gameObject.SetActive(message != null);
            _status.text = message;
            ((RectTransform)_primary.transform).anchoredPosition = new Vector2(secondary == null ? 0 : 212, 32);
            ((RectTransform)_secondary.transform).anchoredPosition = new Vector2(primary == null ? 0 : -212, 32);
            SetButton(_primary, primary);
            SetButton(_secondary, secondary);
        }

        private static void SetButton(Button button, string label)
        {
            button.gameObject.SetActive(label != null);
            if (label != null) button.GetComponentInChildren<TMP_Text>().text = label;
        }

        private IEnumerator WaitAnswer()
        {
            while (_answer == 0) yield return null;
            _primary.gameObject.SetActive(false);
            _secondary.gameObject.SetActive(false);
            _status.transform.parent.gameObject.SetActive(false);
            _allowJab = false;
        }

        private void Answer(int value)
        {
            if (Time.unscaledTime < _unlock || _answer != 0) return;
            if ((value == 1 ? _primary : _secondary).gameObject.activeSelf) _answer = value;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (_choice ? keys.yKey.wasPressedThisFrame : keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)
                Answer(1);
            if (keys.nKey.wasPressedThisFrame) Answer(2);
        }
    }
}
