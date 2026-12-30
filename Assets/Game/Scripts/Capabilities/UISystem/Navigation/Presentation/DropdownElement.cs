using CatGame.Core;
using CatGame.Core.Enums;
using CatGame.Core.Data;
using CatGame.Core.Interfaces;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CatGame.Capabilities.UISystem
{
    public class DropdownElement : NavigableElement
    {
        public class ValueChangedEvent : EventArgs
        {
            public readonly int Index;

            public ValueChangedEvent(int index)
            {
                Index = index;
            }
        }

        public int Value => selectedValue;
        public int Count => valueList != null ? valueList.Count : 0;
        public event EventHandler<ValueChangedEvent> OnValueChanged;

        [Header("Dropdown Settings")]
        [SerializeField] private TextMeshProUGUI valueText;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color disableColor = Color.white;

        [Header("Dropdown Sounds")]
        [SerializeField] private AudioData onValueChangeSound;

        private IAudioService audioService;

        private readonly List<string> valueList = new();
        private int selectedValue;


        private bool isHolding;

        protected override void Awake()
        {
            base.Awake();
            TryChangeValue(selectedValue);
        }

        private void Start()
        {
            audioService = ServiceLocator.Get<IAudioService>();
        }

        public void AddOptions(params string[] options)
        {
            foreach (var item in options)
                valueList.Add(item);
        }

        public void RemoveOptions(string option)
        {
            valueList.Remove(option);
        }

        public string GetOption(int value)
        {
            return valueList[value];
        }

        public void ClearOptions()
        {
            valueList.Clear();
        }

        public void NextOption()
        {
            if (valueList.Count == 0)
            {
                Core.Logger.LogWarning("Zero elementos na lista");
                return;
            }

            RemoveNullValues();

            int goingValue = (selectedValue + 1) % valueList.Count;

            if (!TryChangeValue(goingValue))
                return;

            audioService?.PlaySFXClip(onValueChangeSound, false);

            OnValueChanged?.Invoke(this, new ValueChangedEvent(goingValue));
        }

        public void PreviousOption()
        {
            RemoveNullValues();

            int goingValue = --selectedValue == -1
                ? valueList.Count - 1
                : selectedValue;

            if (!TryChangeValue(goingValue))
                return;

            audioService?.PlaySFXClip(onValueChangeSound, false);

            OnValueChanged?.Invoke(this, new ValueChangedEvent(goingValue));
        }

        public void SetValue(int newValuevalue)
        {
            TryChangeValue(newValuevalue);
        }

        private bool TryChangeValue(int newValue)
        {        
            if (valueList == null || valueList.Count == 0)
                return false;

            selectedValue = newValue;
            valueText.text = valueList[selectedValue];

            return true;
        }

        private void RemoveNullValues()
        {
            if (valueList == null || valueList.Count == 0)
                return;

            valueList.RemoveAll(x => x == null);
        }

        protected override void OnFocusedByPlayer(PlayerId player, NavigationMode navigationMode)
        {
            base.OnFocusedByPlayer(player, navigationMode);
            
            IPlayerInputController inputController = ServiceLocator.Get<IInputService>().GetInputFromLocalPlayer(player.Id);
            inputController.Navigation.performed += Navigation_performed;
            inputController.Navigation.canceled += Navigation_canceled;
        }

        

        protected override void OnUnfocusedByPlayer(PlayerId player, NavigationMode navigationMode)
        {
            base.OnUnfocusedByPlayer(player, navigationMode);

            IPlayerInputController inputController = ServiceLocator.Get<IInputService>().GetInputFromLocalPlayer(player.Id);
            inputController.Navigation.performed -= Navigation_performed;
            inputController.Navigation.canceled -= Navigation_canceled;
        }

        public override void SetOptionInteractable(bool value)
        {
            base.SetOptionInteractable(value);
            valueText.color = value ? normalColor : disableColor;
        }

        private void Navigation_performed(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (isHolding) return;

            Vector2 navigationValue = context.ReadValue<Vector2>();

            switch (navigationValue.x)
            {
                case 1: NextOption(); break;
                case -1: PreviousOption(); break;
            }

            isHolding = true;
        }

        private void Navigation_canceled(UnityEngine.InputSystem.InputAction.CallbackContext obj)
        {
            isHolding = false;
        }
    }
}