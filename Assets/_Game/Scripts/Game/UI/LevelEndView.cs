using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Lean.Pool;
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

        private readonly List<Image> confetti = new(64);
        private LeanGameObjectPool confettiPool;
        private Sequence sequence;

        private void Awake()
        {
            confettiTemplate.gameObject.SetActive(false);
            var poolObject = new GameObject("ConfettiPool");
            poolObject.transform.SetParent(transform, false);
            confettiPool = poolObject.AddComponent<LeanGameObjectPool>();
            confettiPool.Notification = LeanGameObjectPool.NotificationType.None;
            confettiPool.Preload = confettiCount;
            confettiPool.Prefab = confettiTemplate.gameObject;
            confettiPool.PreloadAll();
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
            for (var i = confetti.Count - 1; i >= 0; i--)
            {
                DespawnConfetti(confetti[i]);
            }

            confetti.Clear();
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
            for (var i = 0; i < confettiCount; i++)
            {
                var clone = confettiPool.Spawn(confettiArea);
                var image = clone != null ? clone.GetComponent<Image>() : null;
                if (image == null)
                {
                    continue;
                }

                confetti.Add(image);
                image.color = confettiColors.Length > 0 ? confettiColors[i % confettiColors.Length] : Color.white;
                var piece = image.rectTransform;
                var startX = Random.Range(area.xMin, area.xMax);
                var duration = Random.Range(minConfettiFallDuration, maxConfettiFallDuration);
                piece.localScale = Vector3.one;
                piece.anchoredPosition = new Vector2(startX, area.yMax + Random.Range(0f, area.height * ConfettiStartHeightRatio));
                piece.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                piece.DOAnchorPosY(area.yMin - ConfettiEndMargin, duration).SetEase(Ease.InQuad).OnComplete(() => ReleaseConfetti(image));
                piece.DOAnchorPosX(startX + Random.Range(-ConfettiSway, ConfettiSway), duration).SetEase(Ease.InOutSine);
                piece.DOLocalRotate(new Vector3(0f, 0f, Random.Range(ConfettiMinSpin, ConfettiMaxSpin)), duration, RotateMode.FastBeyond360).SetRelative().SetEase(Ease.Linear);
            }
        }

        private void ReleaseConfetti(Image image)
        {
            if (confetti.Remove(image))
            {
                DespawnConfetti(image);
            }
        }

        private void DespawnConfetti(Image image)
        {
            if (image == null)
            {
                return;
            }

            var piece = image.rectTransform;
            piece.DOKill();
            piece.localRotation = Quaternion.identity;
            piece.localScale = Vector3.one;
            piece.anchoredPosition = Vector2.zero;
            if (confettiPool != null)
            {
                confettiPool.Despawn(image.gameObject);
            }
        }

        private void KillTweens()
        {
            sequence?.Kill();
            sequence = null;
            title.DOKill();
            for (var i = 0; i < confetti.Count; i++)
            {
                if (confetti[i] != null)
                {
                    confetti[i].rectTransform.DOKill();
                }
            }
        }

        private void OnDestroy()
        {
            KillTweens();
        }
    }
}
