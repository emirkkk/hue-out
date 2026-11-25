

using System;
using StompyRobot.SRF.Scripts.Components;
using StompyRobot.SRF.Scripts.Helpers;
using StompyRobot.SRF.Scripts.UI;
using UnityEngine;
using UnityEngine.UI;
// ReSharper disable once RedundantUsingDirective

namespace StompyRobot.SRDebugger.Scripts.UI.Controls.Data
{
    public class EnumControl : DataBoundControl
    {
        private object _lastValue;
        private string[] _names;
        private Enum[] _values;

        [RequiredField] public LayoutElement ContentLayoutElement;

        public GameObject[] DisableOnReadOnly;

        [RequiredField] public SRSpinner Spinner;

        [RequiredField] public Text Title;

        [RequiredField] public Text Value;

        protected override void Start()
        {
            base.Start();
        }

        protected override void OnBind(string propertyName, Type t)
        {
            base.OnBind(propertyName, t);

            Title.text = propertyName;

            Spinner.interactable = !IsReadOnly;

            if (DisableOnReadOnly != null)
            {
                foreach (var child in DisableOnReadOnly)
                {
                    child.SetActive(!IsReadOnly);
                }
            }

            var optionsAttribute = Property.GetAttribute<EnumOptionsAttribute>();
            if (optionsAttribute != null)
            {
                var options = optionsAttribute.GetOptions();
                _names = new string[options.Length];
                _values = new Enum[options.Length];
                for (var i = 0; i < options.Length; i++)
                {
                    _names[i] = options[i].Name;
                    _values[i] = options[i].Value;
                }
            }
            else
            {
                _names = Enum.GetNames(t);
                var values = Enum.GetValues(t);
                _values = new Enum[values.Length];
                for (var i = 0; i < values.Length; i++)
                {
                    _values[i] = (Enum)values.GetValue(i);
                }
            }

            var longestName = "";

            for (var i = 0; i < _names.Length; i++)
            {
                if (_names[i].Length > longestName.Length)
                {
                    longestName = _names[i];
                }
            }

            if (_names.Length == 0)
            {
                return;
            }

            // Set preferred width of content to the largest possible value size

            var width = Value.cachedTextGeneratorForLayout.GetPreferredWidth(longestName,
                Value.GetGenerationSettings(new Vector2(float.MaxValue, Value.preferredHeight)));

            ContentLayoutElement.preferredWidth = width;
        }

        protected override void OnValueUpdated(object newValue)
        {
            _lastValue = newValue;
            var currentIndex = Array.IndexOf(_values, newValue);
            Value.text = currentIndex >= 0 ? _names[currentIndex] : "No Options";
            LayoutRebuilder.MarkLayoutForRebuild(GetComponent<RectTransform>());
        }

        public override bool CanBind(Type type, bool isReadOnly)
        {
#if NETFX_CORE
			return type.GetTypeInfo().IsEnum;
#else
            return type.IsEnum;
#endif
        }

        private void SetIndex(int i)
        {
            if (_values.Length == 0) return;

            UpdateValue(_values[i]);
            Refresh();
        }

        public void GoToNext()
        {
            if (_values.Length == 0) return;

            var currentIndex = Array.IndexOf(_values, _lastValue);
            SetIndex(SRMath.Wrap(_values.Length, currentIndex + 1));
        }

        public void GoToPrevious()
        {
            if (_values.Length == 0) return;

            var currentIndex = Array.IndexOf(_values, _lastValue);
            SetIndex(SRMath.Wrap(_values.Length, currentIndex - 1));
        }
    }
}
