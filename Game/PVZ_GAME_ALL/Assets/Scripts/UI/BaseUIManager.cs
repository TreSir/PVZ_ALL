using System.Collections.Generic;
using UnityEngine;
using GameBase;
using Config;
using SourceLoad;
using DataManager;

namespace UI
{
    /// <summary>
    /// UI 层级，数值越大显示越靠前
    /// </summary>
    public enum UILayer
    {
        Background = 0,    // 背景层
        Normal = 1000,     // 普通层
        Popup = 2000,      // 弹窗层
        Top = 3000         // 顶层（提示、加载）
    }

    public class BaseUIManager : IGameSystem
    {
        private static BaseUIManager _instance;
        public static BaseUIManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new BaseUIManager();
                }
                return _instance;
            }
        }

        public int Priority => 2000;

        private const string ConfigPath = "Configs/GameSettingConfig";
        private const string UIPrefabRoot = "Prefabs/UI/";

        private Dictionary<string, string> _customPathDict;
        private Dictionary<string, GameObject> _prefabDict;
        private Dictionary<string, BasePanel> _panelDict;
        private Dictionary<string, UILayer> _panelLayerDict;
        private Dictionary<string, Queue<BasePanel>> _panelPool;
        private List<string> _panelStack;
        private Dictionary<UILayer, int> _layerOffsets;

        public IReadOnlyDictionary<string, BasePanel> PanelDict => _panelDict;
        public IReadOnlyList<string> PanelStack => _panelStack;

        private Transform _uiRoot;
        private GameObject _panelPoolRoot;
        private bool _usePool = true;
        private int _initialPoolSize = 5;
        private bool _isInitialized;

        public Transform UIRoot
        {
            get
            {
                if (_uiRoot == null)
                {
                    var canvas = GameObject.Find("Canvas");
                    if (canvas != null)
                    {
                        _uiRoot = canvas.transform;
                    }
                    else
                    {
                        _uiRoot = new GameObject("Canvas").transform;
                    }
                }
                return _uiRoot;
            }
        }

        public BaseUIManager()
        {
            if (_instance != null && _instance != this)
            {
                return;
            }
            _instance = this;
            InitDics();
        }

        private void InitDics()
        {
            _prefabDict = new Dictionary<string, GameObject>();
            _panelDict = new Dictionary<string, BasePanel>();
            _panelLayerDict = new Dictionary<string, UILayer>();
            _panelPool = new Dictionary<string, Queue<BasePanel>>();
            _customPathDict = new Dictionary<string, string>();
            _panelStack = new List<string>();
            _layerOffsets = new Dictionary<UILayer, int>();
        }

        public void RegisterCustomPath(string panelName, string customPath)
        {
            if (string.IsNullOrEmpty(panelName) || string.IsNullOrEmpty(customPath))
            {
                Debug.LogWarning("[BaseUIManager] Panel name and path cannot be null or empty");
                return;
            }

            _customPathDict[panelName] = customPath;
        }

        #region IGameSystem Implementation

        public void Initialize()
        {
            if (_isInitialized)
            {
                Debug.LogWarning("[BaseUIManager] Already initialized");
                return;
            }

            Debug.Log("[BaseUIManager] Initializing...");

            var config = DataManager.DataManager.HasInstance
                ? DataManager.DataManager.Instance.LoadConfig<GameSettingConfig>(ConfigPath)
                : null;
            if (config == null)
            {
                Debug.LogError($"[BaseUIManager] Config not found at Resources/{ConfigPath}");
                _isInitialized = true;
                return;
            }

            _usePool = config.ui.enablePanelPool;
            _initialPoolSize = config.ui.panelPoolInitialSize;

            if (!string.IsNullOrEmpty(config.ui.startupPanelName))
            {
                OpenStartupPanel(config.ui.startupPanelName);
            }

            _isInitialized = true;
            Debug.Log("[BaseUIManager] Initialized successfully");
        }

        public void Shutdown()
        {
            Debug.Log("[BaseUIManager] Shutting down...");

            foreach (var kvp in _panelDict)
            {
                kvp.Value?.DestroyPanel();
            }
            _panelDict.Clear();
            _panelLayerDict.Clear();
            _panelStack.Clear();

            foreach (var pool in _panelPool.Values)
            {
                while (pool.Count > 0)
                {
                    pool.Dequeue()?.DestroyPanel();
                }
            }
            _panelPool.Clear();

            if (_panelPoolRoot != null)
            {
                var go = _panelPoolRoot;
                _panelPoolRoot = null;
                if (go != null)
                {
                    if (Application.isPlaying)
                        UnityEngine.Object.Destroy(go);
                    else
                        UnityEngine.Object.DestroyImmediate(go);
                }
            }

            _layerOffsets.Clear();
            _isInitialized = false;
        }

        private void OpenStartupPanel(string panelName)
        {
            var panel = OpenPanel(panelName);
            if (panel != null)
            {
                Debug.Log($"[BaseUIManager] Opened startup panel: {panelName}");
            }
            else
            {
                Debug.LogError($"[BaseUIManager] Failed to open startup panel: {panelName}");
            }
        }

        #endregion

        #region Panel Management

        private string GetPanelPath(string panelName)
        {
            if (_customPathDict.TryGetValue(panelName, out var customPath))
            {
                return customPath;
            }
            return panelName;
        }

        /// <summary>
        /// 以默认层级（Normal）打开面板
        /// </summary>
        public BasePanel OpenPanel(string panelName)
        {
            return OpenPanel(panelName, UILayer.Normal);
        }

        /// <summary>
        /// 以指定层级打开面板
        /// </summary>
        public BasePanel OpenPanel(string panelName, UILayer layer)
        {
            if (_panelDict.TryGetValue(panelName, out var panel))
            {
                Debug.Log($"[BaseUIManager] Panel {panelName} is already opened");
                panel.SetActive(true);
                return panel;
            }

            if (_usePool && _panelPool.TryGetValue(panelName, out var pool) && pool.Count > 0)
            {
                panel = pool.Dequeue();
                _panelDict[panelName] = panel;
                _panelLayerDict[panelName] = layer;
                panel.transform.SetParent(UIRoot, false);
                panel.OpenPanel();
                UpdatePanelSortingOrder(panel.gameObject, layer);
                _panelStack.Add(panelName);
                return panel;
            }

            string path = GetPanelPath(panelName);

            GameObject prefab = null;
            if (!_prefabDict.TryGetValue(panelName, out prefab))
            {
                prefab = ResourceManager.Load<GameObject>(UIPrefabRoot + path);
                if (prefab == null)
                {
                    Debug.LogWarning($"[BaseUIManager] Panel prefab not found: {UIPrefabRoot}{path}");
                    return null;
                }
                _prefabDict[panelName] = prefab;
            }

            GameObject panelObject = UnityEngine.Object.Instantiate(prefab, UIRoot, false);
            panel = panelObject.GetComponent<BasePanel>();
            if (panel == null)
            {
                Debug.LogWarning($"[BaseUIManager] Panel {panelName} does not have BasePanel component");
                UnityEngine.Object.Destroy(panelObject);
                return null;
            }

            _panelDict[panelName] = panel;
            _panelLayerDict[panelName] = layer;
            panel.OpenPanel();
            UpdatePanelSortingOrder(panelObject, layer);
            _panelStack.Add(panelName);

            return panel;
        }

        private void UpdatePanelSortingOrder(GameObject panelObject, UILayer layer)
        {
            var canvas = panelObject.GetComponent<UnityEngine.Canvas>();
            if (canvas != null)
            {
                if (!_layerOffsets.TryGetValue(layer, out int offset))
                    offset = 0;
                canvas.sortingOrder = (int)layer + offset;
                _layerOffsets[layer] = offset + 1;
            }
        }

        /// <summary>
        /// 查询面板当前所在层级
        /// </summary>
        public bool TryGetPanelLayer(string panelName, out UILayer layer)
        {
            return _panelLayerDict.TryGetValue(panelName, out layer);
        }

        public bool ClosePanel(string panelName)
        {
            if (!_panelDict.TryGetValue(panelName, out var panel))
            {
                Debug.LogWarning($"[BaseUIManager] Panel not found: {panelName}");
                return false;
            }

            if (panel == null)
            {
                _panelDict.Remove(panelName);
                _panelLayerDict.Remove(panelName);
                _panelStack.Remove(panelName);
                return false;
            }

            if (_usePool && panel.gameObject != null)
            {
                ReturnToPool(panelName, panel);
            }
            else
            {
                panel.DestroyPanel();
            }

            _panelDict.Remove(panelName);
            _panelLayerDict.Remove(panelName);
            _panelStack.Remove(panelName);
            return true;
        }

        private void ReturnToPool(string panelName, BasePanel panel)
        {
            if (panel == null || panel.gameObject == null)
            {
                return;
            }

            panel.ClosePanel();

            if (!_panelPool.TryGetValue(panelName, out var pool))
            {
                pool = new Queue<BasePanel>();
                _panelPool[panelName] = pool;
            }

            if (_panelPoolRoot == null)
            {
                _panelPoolRoot = new GameObject("[UI_Panel_Pool]");
                UnityEngine.Object.DontDestroyOnLoad(_panelPoolRoot);
            }

            panel.transform.SetParent(_panelPoolRoot.transform, false);
            panel.gameObject.SetActive(false);
            pool.Enqueue(panel);

            Debug.Log($"[BaseUIManager] Panel {panelName} returned to pool. Pool size: {pool.Count}");
        }

        /// <summary>
        /// 关闭栈顶面板（返回上一面板）
        /// </summary>
        public bool Back()
        {
            if (_panelStack.Count == 0)
                return false;

            string last = _panelStack[_panelStack.Count - 1];
            return ClosePanel(last);
        }

        /// <summary>
        /// 依次关闭栈顶面板，直到（含）指定面板为止
        /// </summary>
        public bool BackTo(string panelName)
        {
            if (!_panelStack.Contains(panelName))
                return false;

            while (_panelStack.Count > 0)
            {
                string top = _panelStack[_panelStack.Count - 1];
                if (top == panelName)
                    break;
                ClosePanel(top);
            }
            return true;
        }

        public void CloseAllPanel()
        {
            if (_panelDict == null || _panelDict.Count == 0)
                return;

            var panelNames = new List<string>(_panelDict.Keys);
            foreach (var panelName in panelNames)
            {
                ClosePanel(panelName);
            }
        }

        public bool IsPanelOpened(string panelName)
        {
            return _panelDict.ContainsKey(panelName);
        }

        public BasePanel GetPanel(string panelName)
        {
            if (_panelDict.TryGetValue(panelName, out var panel))
            {
                return panel;
            }
            return null;
        }

        public bool TryGetPanel(string panelName, out BasePanel panel)
        {
            return _panelDict.TryGetValue(panelName, out panel);
        }

        public void PreloadPanel(string panelName)
        {
            string path = GetPanelPath(panelName);

            if (!_prefabDict.TryGetValue(panelName, out var prefab))
            {
                prefab = ResourceManager.Load<GameObject>(UIPrefabRoot + path);
                if (prefab != null)
                {
                    _prefabDict[panelName] = prefab;
                }
                else
                {
                    Debug.LogWarning($"[BaseUIManager] Panel prefab not found for preload: {UIPrefabRoot}{path}");
                    return;
                }
            }

            if (!_panelPool.ContainsKey(panelName))
            {
                _panelPool[panelName] = new Queue<BasePanel>();
            }

            var pool = _panelPool[panelName];
            for (int i = 0; i < _initialPoolSize; i++)
            {
                var panelObj = UnityEngine.Object.Instantiate(prefab, _panelPoolRoot != null ? _panelPoolRoot.transform : null, false);
                var panel = panelObj.GetComponent<BasePanel>();
                if (panel != null)
                {
                    panelObj.SetActive(false);
                    pool.Enqueue(panel);
                }
                else
                {
                    UnityEngine.Object.Destroy(panelObj);
                }
            }

            Debug.Log($"[BaseUIManager] Preloaded {panelName}, count: {pool.Count}");
        }

        public void ClearPool()
        {
            foreach (var pool in _panelPool.Values)
            {
                while (pool.Count > 0)
                {
                    pool.Dequeue()?.DestroyPanel();
                }
            }
            _panelPool.Clear();

            if (_panelPoolRoot != null)
            {
                var go = _panelPoolRoot;
                _panelPoolRoot = null;

                if (go != null && !go.Equals(null))
                {
                    if (Application.isPlaying)
                        UnityEngine.Object.Destroy(go);
                    else
                        UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        #endregion
    }
}
