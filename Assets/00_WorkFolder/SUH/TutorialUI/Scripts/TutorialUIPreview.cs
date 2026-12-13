using _00_WorkFolder.SUH.TutorialUI.Scripts.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    public sealed class TutorialUIPreview : MonoBehaviour
    {
        private const int PracticeGoal = 3;
        private const string Speaker = "COACH";

        private static readonly string[] Lines =
        {
            "왔구나, 신입. 링에 오르기 전에 몸부터 풀자.",
            "화면 속 신호에 맞춰 움직이면 돼. 공격은 셋, 방어도 셋이다."
        };

        [SerializeField] private TutorialCutsceneView _cutscene;
        [SerializeField] private TutorialBannerView _banner;
        [SerializeField] private TutorialMoveCardView _card;
        [SerializeField] private TutorialPracticeView _practice;
        [SerializeField] private TutorialPanel _rules;
        [SerializeField] private TutorialClearView _clear;
        [SerializeField] private TutorialMoveSO[] _moves;

        private int _screen;
        private int _step;

        public TutorialMoveSO[] Moves => _moves;
        public TutorialBannerView Banner => _banner;
        public TutorialMoveCardView Card => _card;
        public TutorialPracticeView Practice => _practice;
        public TutorialPanel Rules => _rules;
        public TutorialClearView Clear => _clear;

        private void Start() => Open(1);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame) Open(1);
            if (keyboard.digit2Key.wasPressedThisFrame) Open(2);
            if (keyboard.digit3Key.wasPressedThisFrame) Open(3);
            if (keyboard.digit4Key.wasPressedThisFrame) Open(4);
            if (keyboard.digit5Key.wasPressedThisFrame) Open(5);
            if (keyboard.digit6Key.wasPressedThisFrame) Open(6);
            if (keyboard.spaceKey.wasPressedThisFrame) Next();
            if (keyboard.backspaceKey.wasPressedThisFrame && _screen == 4) _practice.Report(false);
            if (keyboard.enterKey.wasPressedThisFrame && _screen == 1) _cutscene.Hide();
        }

        public void Open(int screen)
        {
            _screen = screen;
            _step = 0;
            _cutscene.Hide();
            _banner.Hide();
            _card.Hide();
            _practice.Hide();
            _rules.Hide();
            _clear.Hide();

            switch (screen)
            {
                case 1:
                    _cutscene.Show();
                    _cutscene.ShowTitle("TRAINING DAY", "TUTORIAL · ROOKIE CAMP");
                    break;
                case 2:
                    _banner.Play(MoveCategory.Attack);
                    break;
                case 3:
                    _card.Open(_moves[0], 1, _moves.Length);
                    break;
                case 4:
                    _practice.Begin(_moves[0], PracticeGoal);
                    break;
                case 5:
                    _rules.Show();
                    break;
                case 6:
                    _clear.Open(_moves);
                    break;
            }
        }

        public void Next()
        {
            if (_screen == 1) NextLine();
            else if (_screen == 2) _banner.Play((MoveCategory)(++_step % 2));
            else if (_screen == 3) _card.Open(_moves[++_step % _moves.Length], _step % _moves.Length + 1, _moves.Length);
            else if (_screen == 4) NextRep();
        }

        private void NextLine()
        {
            if (_cutscene.IsTyping) _cutscene.CompleteLine();
            else if (_step < Lines.Length) _cutscene.Say(Speaker, Lines[_step++]);
            else _cutscene.Hide();
        }

        private void NextRep()
        {
            if (_practice.IsDone) _practice.Begin(_moves[++_step % _moves.Length], PracticeGoal);
            else _practice.Report(true);
        }
    }
}
