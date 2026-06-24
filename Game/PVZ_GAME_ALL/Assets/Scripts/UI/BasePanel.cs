using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public enum UILifeCycleState
    {
        None,
        Opening,
        Opened,
        Paused,
        Resumed,
        Closing,
        Closed
    }

    public abstract class BasePanel : MonoBehaviour
    {
        public abstract string UIName { get; }

        protected UILifeCycleState _state = UILifeCycleState.None;
        public UILifeCycleState State => _state;

        public abstract void InitUI();

        protected virtual void Awake()
        {
            _state = UILifeCycleState.None;
            InitUI();
        }

        protected virtual void OnEnable()
        {
            if (_state == UILifeCycleState.Paused)
            {
                _state = UILifeCycleState.Resumed;
                OnResume();
            }
        }

        protected virtual void OnDisable()
        {
            if (_state == UILifeCycleState.Opened)
            {
                _state = UILifeCycleState.Paused;
                OnPause();
            }
        }

        public virtual void OpenPanel()
        {
            _state = UILifeCycleState.Opening;
            SetActive(true);
            OnBeforeOpen();
            _state = UILifeCycleState.Opened;
            OnOpened();
        }

        /// <summary>
        /// 关闭面板：仅执行生命周期回调与停用，不销毁 GameObject。
        /// 池化复用由 BaseUIManager 控制；如需销毁请调用 <see cref="DestroyPanel"/>。
        /// </summary>
        public virtual void ClosePanel()
        {
            if (_state == UILifeCycleState.Closing || _state == UILifeCycleState.Closed)
                return;

            _state = UILifeCycleState.Closing;
            OnBeforeClose();
            SetActive(false);
            _state = UILifeCycleState.Closed;
        }

        /// <summary>
        /// 关闭并销毁面板 GameObject。池化场景下应调用 ClosePanel() 而非此方法。
        /// </summary>
        public virtual void DestroyPanel()
        {
            if (_state != UILifeCycleState.Closed)
            {
                ClosePanel();
            }

            if (gameObject != null)
            {
                if (Application.isPlaying)
                    Destroy(gameObject);
                else
                    DestroyImmediate(gameObject);
            }
        }

        public virtual void SetActive(bool _bool)
        {
            gameObject.SetActive(_bool);
        }

        protected virtual void OnBeforeOpen() { }
        protected virtual void OnOpened() { }
        protected virtual void OnPause() { }
        protected virtual void OnResume() { }
        protected virtual void OnBeforeClose() { }
    }
}
