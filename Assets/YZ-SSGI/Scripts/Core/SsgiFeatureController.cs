using System;
using System.Collections;
using GI2022;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using YZ_SSGI.Scripts.Rendering;

namespace YZ_SSGI.Scripts.Core
{
    public class SsgiFeatureController : MonoBehaviour
    {
        private enum State
        {
            Disabled,
            EnabledHalf,
            EnabledFull
        }

        public UniversalRendererData urpRenderer;
        public int screenshotSuperSize = 2;

        private float _lerp;
        private State _state;
        private SsgiFeature _feature;
        private bool _isBusy;

        private SSGIActions _actions;

        private void Awake()
        {
            _actions = new SSGIActions();
            _actions.SSGIControl.Switch.performed += OnSwitchPerformed;
            _actions.SSGIControl.Snapshot.performed += OnSnapshotPerformed;
            foreach (var ft in urpRenderer.rendererFeatures)
            {
                if (ft is not SsgiFeature ssgiFeature) continue;
                _feature = ssgiFeature;
                _state = ssgiFeature.isActive ? State.EnabledFull : State.Disabled;
                _lerp = ssgiFeature.isActive ? 1f : 0f;
                return;
            }
        }

        private void OnEnable()
        {
            _actions.Enable();
        }

        private void OnDisable()
        {
            _actions?.Disable();
        }

        private void OnDestroy()
        {
            if (!_feature) return;
            _feature.SetActive(true);
            _feature.Settings.debugScreenCoverage = 1f;
        }

        private void OnSwitchPerformed(InputAction.CallbackContext context)
        {
            ToggleFeature();
        }

        private void OnSnapshotPerformed(InputAction.CallbackContext context)
        {
            ScreenCapture.CaptureScreenshot(
                $"{Application.dataPath}/YZ-SSGI - {SceneManager.GetActiveScene().name}" +
                $" - {DateTime.Now:yyyy-MM-dd-HH-mm-ss}" +
                $" - {(_feature.isActive ? "ON" : "OFF")}.png",
                screenshotSuperSize);
            Debug.Log($"截图已保存！地址：{Application.dataPath}/YZ-SSGI-{SceneManager.GetActiveScene().name}");
        }

        private void ToggleFeature()
        {
            if (_isBusy)
            {
                return;
            }
            _isBusy = true;
            StartCoroutine(HandleToggleFeature());
        }

        private IEnumerator HandleToggleFeature()
        {
            float targetLerp;
            State targetState;

            switch (_state)
            {
                case State.Disabled:
                    _feature.SetActive(true);
                    _feature.Settings.debugScreenCoverage = 0f;
                    targetLerp = 0.5f;
                    targetState = State.EnabledHalf;
                    break;
                case State.EnabledHalf:
                    targetLerp = 1f;
                    targetState = State.EnabledFull;
                    break;
                case State.EnabledFull:
                    targetLerp = 0f;
                    targetState = State.Disabled;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            while (!Mathf.Approximately(_lerp, targetLerp))
            {
                _lerp = Mathf.MoveTowards(_lerp, targetLerp, Time.deltaTime / 1.5f);
                _feature.Settings.debugScreenCoverage = _lerp;
                yield return null;
            }
            
            _state = targetState;
            if (_state == State.Disabled)
            {
                _feature.SetActive(false);
            }

            _isBusy = false;
        }
    }
}