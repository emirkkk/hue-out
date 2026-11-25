using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Game.Scripts.Game.UI
{
    public class LevelEndView : MonoBehaviour
    {
        private const float ConfettiStartHeightRatio = 0.25f;
        private const float ConfettiEndMargin = 100f;
        private const float ConfettiSway = 140f;
        private const float ConfettiMinSpin = 360f;
        private const float ConfettiMaxSpin = 900f;

        [SerializeField] private RectTransform title;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform confettiArea;
        [SerializeField] private Image confettiTemplate;
        [SerializeField] private Color[] confettiColors;
        [SerializeField] private int confettiCount = 40;
        [SerializeField] private string winMessage = "Level Complete!";
        [SerializeField] private string failMessage = "Time's Up!";
        [SerializeField] private float startDelay = 0.35f;
        [SerializeField] private float titleInDuration = 0.45f;
        [SerializeField] private float holdDuration = 0.8f;
        [SerializeField] private float titleOutDuration = 0.2f;
        [SerializeField] private float minConfettiFallDuration = 1.4f;
        [SerializeField] private float maxConfettiFallDuration = 2.2f;

        private Image[] confetti;
        private Sequence sequence;

        private void Awake()
        {
            confetti = new Image[confettiCount];
            for (var i = 0; i < confettiCount; i++)
            {
                confetti[i] = Instantiate(confettiTemplate, confettiArea);
                confetti[i].color = confettiColors[i % confettiColors.Length];
            }

            confettiTemplate.gameObject.SetActive(false);
            Hide();
        }

        public UniTask PlayWin()
        {
            return Play(winMessage, true);
        }

        public UniTask PlayFail()
        {
            return Play(failMessage, false);
        }

        public void Hide()
        {
            KillTweens();
            title.localScale = Vector3.zero;
            for (var i = 0; i < confetti.Length; i++)
            {
                confetti[i].gameObject.SetActive(false);
            }
        }

        private async UniTask Play(string message, bool withConfetti)
        {
            Hide();
            titleText.text = message;

            var playing = DOTween.Sequence();
            playing.AppendInterval(startDelay);
            if (withConfetti)
            {
                playing.AppendCallback(LaunchConfetti);
            }

            playing.Append(title.DOScale(1f, titleInDuration).SetEase(Ease.OutBack));
            playing.AppendInterval(holdDuration);
            playing.Append(title.DOScale(0f, titleOutDuration).SetEase(Ease.InBack));
            sequence = playing;

            await playing.AsyncWaitForCompletion();
            if (sequence == playing)
            {
                sequence = null;
            }
        }

        private void LaunchConfetti()
        {
            var area = confettiArea.rect;
            for (var i = 0; i < confetti.Length; i++)
            {
                var piece = confetti[i].rectTransform;
                var startX = Random.Range(area.xMin, area.xMax);
                var duration = Random.Range(minConfettiFallDuration, maxConfettiFallDuration);
                piece.gameObject.SetActive(true);
                piece.anchoredPosition = new Vector2(startX, area.yMax + Random.Range(0f, area.height * ConfettiStartHeightRatio));
                piece.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                piece.DOAnchorPosY(area.yMin - ConfettiEndMargin, duration).SetEase(Ease.InQuad);
                piece.DOAnchorPosX(startX + Random.Range(-ConfettiSway, ConfettiSway), duration).SetEase(Ease.InOutSine);
                piece.DOLocalRotate(new Vector3(0f, 0f, Random.Range(ConfettiMinSpin, ConfettiMaxSpin)), duration, RotateMode.FastBeyond360).SetRelative().SetEase(Ease.Linear);
            }
        }

        private void KillTweens()
        {
            sequence?.Kill();
            sequence = null;
            title.DOKill();
            for (var i = 0; i < confetti.Length; i++)
            {
                confetti[i].rectTransform.DOKill();
            }
        }

        private void OnDestroy()
        {
            KillTweens();
        }
    }
}
