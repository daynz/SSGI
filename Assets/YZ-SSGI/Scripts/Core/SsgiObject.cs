using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using YZ_SSGI.Scripts.Data;
using YZ_SSGI.Scripts.Rendering;

namespace YZ_SSGI.Scripts.Core
{
    [ExecuteInEditMode]
    public class SsgiObject : MonoBehaviour
    {
        /// <summary>
        /// 判断是否需要渲染 SSGI 遮罩
        /// 条件：关闭阴影、全向发光、强度不为默认值
        /// </summary>
        public bool RequiresSsgiMaskRendering =>
            !castShadows || omniDirectional ||
            !Mathf.Approximately(emitIntensity, 1f) ||
            !Mathf.Approximately(lightReceiveIntensity, 1f) ||
            !Mathf.Approximately(shadowReceiveIntensity, 1f);

        /// <summary>
        /// 判断是否需要执行顶点扩展渲染
        /// </summary>
        public bool RequiresVertexExpandRendering => vertexExpand != Vector3.zero;

        [Header("启动与收集设置")] [Tooltip("启动延迟：启用后等待1帧再收集渲染器，避免初始化错误")] [SerializeField]
        private bool delayStartup = true;

        [Tooltip("递归收集：启用后会收集自身及所有子物体的渲染器")] [SerializeField]
        private bool recursive = true;

        [Tooltip("包含子网格：如果模型有多个子网格，请务必启用")] [SerializeField]
        private bool hasSubMeshes;

        [Header("光照覆盖设置")] [Tooltip("全向发光：适合自发光物体\n关闭 = 聚光式单向发光；开启 = 360°全向发光")] [SerializeField]
        private bool omniDirectional;

        [Tooltip("发光强度：物体反射/发射的光线强度")] [SerializeField]
        private float emitIntensity = 1f;

        [Tooltip("接收光照强度：物体接收全局光照的强度系数")] [SerializeField]
        private float lightReceiveIntensity = 1f;

        [Tooltip("接收阴影强度：物体接收阴影的强度系数")] [SerializeField]
        private float shadowReceiveIntensity = 1f;

        [Header("顶点扩展（调试：光线捕获通道可见）")] [Tooltip("顶点扩展：放大物体投射区域，解决小物体（灯带）发光闪烁问题")] [SerializeField]
        private Vector3 vertexExpand = Vector3.zero;

        [Tooltip("顶点偏移：整体偏移发光几何体位置")] [SerializeField]
        private Vector3 vertexOffset = Vector3.zero;

        [Tooltip("扩展模式：0 = 沿法线扩展；1 = 沿顶点位置扩展；0.5 = 混合模式")] [Range(0f, 1f)] [SerializeField]
        private float normalVsVertexPos = 0.5f;

        [Header("光线步进厚度设置")] [Tooltip("额外厚度：给光线步进厚度检测增加厚度，需在全局SSGI设置中开启厚度遮罩层")] [SerializeField]
        private float rayMarchAdditionalThickness;

        [Tooltip("投射阴影：关闭可禁止此物体产生SSGI光线阴影")] [SerializeField]
        private bool castShadows = true;

        [Header("深度裁剪与偏移")] [Tooltip("深度裁剪偏移：顶点动画物体可适当增大；-1 = 使用全局默认值")] [SerializeField]
        private float clipDepthBias = -1f;

        [Header("透明度裁剪设置")] [Tooltip("启用透明度裁剪：使用纹理Alpha通道剔除透明区域")] [SerializeField]
        private bool applyAlphaClipping;

        [Tooltip("Alpha测试纹理属性名：留空可提升性能，默认使用主纹理与基础贴图")] [SerializeField]
        private List<string> alphaTestTexturePropertyNames = new()
        {
            "_MainTex",
            "_BaseMap"
        };

        [Tooltip("Alpha裁剪阈值：大于该值为不透明，小于为透明")] [SerializeField]
        private float alphaTestCutoff = 0.5f;

        [Header("运行时更新设置")] [Tooltip("每帧更新：动态物体必须开启；静态物体关闭可节省性能")] [SerializeField]
        private bool updateEveryFrame;

        public List<Renderer> AffectedRenderers => _affectedRenderers;
        public List<int> SubMeshCounts => _subMeshCounts;

        /// <summary>
        /// 材质属性块：用于高效修改材质属性，避免创建新实例
        /// </summary>
        private MaterialPropertyBlock _block;

        /// <summary>
        /// 受影响的渲染器列表：当前SSGI控制器控制的所有渲染器
        /// </summary>
        private readonly List<Renderer> _affectedRenderers = new();

        /// <summary>
        /// 子网格数量列表：与渲染器对应，记录每个渲染器的子网格数量
        /// </summary>
        private readonly List<int> _subMeshCounts = new();

        /// <summary>
        /// 透明度裁剪纹理字典：缓存每个渲染器对应的Alpha测试纹理
        /// </summary>
        private readonly Dictionary<Renderer, Texture> _alphaClipTextures = new();

        /// <summary>
        /// 非分配材质列表：缓存材质实例，避免GC与重复创建
        /// </summary>
        private readonly List<Material> _nonAllocMaterials = new();

        [ContextMenu("Refresh")]
        public void Refresh()
        {
            Initialize();
        }

        private IEnumerator Start()
        {
            if (!delayStartup) yield break;
            yield return null;
            HookSceneChange();
            Initialize();
        }

        private void OnValidate()
        {
            Initialize();
        }

        private void OnEnable()
        {
            if (SsgiPass.RequestedObjects != null && !SsgiPass.RequestedObjects.Contains(this))
            {
                SsgiPass.RequestedObjects.Add(this);
            }

            HookSceneChange();
            Initialize();
        }

        private void HookSceneChange()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene arg0, LoadSceneMode arg1)
        {
            if (SsgiPass.RequestedObjects != null && !SsgiPass.RequestedObjects.Contains(this))
            {
                SsgiPass.RequestedObjects.Add(this);
            }

            Initialize();
        }

        private void Initialize()
        {
            SearchRenderers();
            ScanAlphaClipTexture();
            ApplyBlock();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;

            if (SsgiPass.RequestedObjects != null)
            {
                SsgiPass.RequestedObjects.Remove(this);
            }

            foreach (var r in _affectedRenderers.Where(r => r))
            {
                r.SetPropertyBlock(null);
            }
        }

        private void LateUpdate()
        {
            if (updateEveryFrame)
            {
                ApplyBlock();
            }
        }

        private void SearchRenderers()
        {
            _affectedRenderers.Clear();
            _subMeshCounts.Clear();

            if (recursive)
            {
                foreach (var r in gameObject.GetComponentsInChildren<Renderer>(true))
                {
                    if (CheckScale(r) && r.GetComponentInParent<SsgiObject>() == this)
                    {
                        AddRenderer(r);
                    }
                }
            }
            else
            {
                var r = GetComponent<Renderer>();
                if (r && CheckScale(r))
                {
                    AddRenderer(r);
                }
            }
        }

        private void AddRenderer(Renderer r)
        {
            _affectedRenderers.Add(r);

            if (hasSubMeshes)
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter && filter.sharedMesh)
                {
                    _subMeshCounts.Add(filter.sharedMesh.subMeshCount);
                }
                else
                {
                    _nonAllocMaterials.Clear();
                    r.GetMaterials(_nonAllocMaterials);
                    _subMeshCounts.Add(_nonAllocMaterials.Count);
                }
            }
            else
            {
                _subMeshCounts.Add(1);
            }
        }

        private bool CheckScale(Renderer r)
        {
            var scale = r.transform.lossyScale;
            return scale is { x: >= 0f, y: >= 0f, z: >= 0f };
        }

        private void ApplyBlock()
        {
            _block ??= new MaterialPropertyBlock();

            foreach (var r in _affectedRenderers)
            {
                _block.Clear();
                r.GetPropertyBlock(_block);
                _block.SetFloat(ShaderIDs.SsgiOmniDirectional, omniDirectional ? -1 : 1);
                _block.SetFloat(ShaderIDs.SsgiCastShadows, castShadows ? 1 : 0);
                _block.SetFloat(ShaderIDs.SsgiEmitIntensity, emitIntensity);
                _block.SetFloat(ShaderIDs.SsgiLightReceiveIntensity, lightReceiveIntensity);
                _block.SetFloat(ShaderIDs.SsgiShadowReceiveIntensity, shadowReceiveIntensity);
                _block.SetFloat(ShaderIDs.SsgiAdditionalThickness, rayMarchAdditionalThickness);
                _block.SetVector(ShaderIDs.SsgiVertexExpand, vertexExpand);
                _block.SetVector(ShaderIDs.SsgiVertexOffset, vertexOffset);
                _block.SetFloat(ShaderIDs.ExpandNormalVsVertexPos, normalVsVertexPos);
                _block.SetFloat(ShaderIDs.ClipDepthBias, clipDepthBias);
                _block.SetFloat(ShaderIDs.AlphaTestCutoff, alphaTestCutoff);
                if (applyAlphaClipping && alphaTestTexturePropertyNames.Count > 0)
                {
                    Texture alphaTestTexture = null;
                    if (_alphaClipTextures.TryGetValue(r, out var texture))
                    {
                        alphaTestTexture = texture;
                    }

                    if (alphaTestTexture)
                    {
                        _block.SetTexture(ShaderIDs.AlphaTestTexture, alphaTestTexture);
                    }
                }

                r.SetPropertyBlock(_block);
            }
        }

        private void ScanAlphaClipTexture()
        {
            if (!applyAlphaClipping)
            {
                return;
            }

            if (alphaTestTexturePropertyNames.Count == 0)
            {
                return;
            }

            _alphaClipTextures.Clear();
            foreach (var r in _affectedRenderers)
            {
                foreach (var propertyName in alphaTestTexturePropertyNames)
                {
                    if (string.IsNullOrEmpty(propertyName))
                    {
                        continue;
                    }

                    var mat = r.sharedMaterial;
                    if (!mat || !mat.HasProperty(propertyName)) continue;
                    try
                    {
                        var tex = mat.GetTexture(propertyName);
                        if (!tex) continue;
                        _alphaClipTextures.Add(r, tex);
                        break;
                    }
                    catch
                    {
                        Debug.Log($"{mat.name} 确实具有属性：{propertyName}，但并非纹理");
                    }
                }
            }
        }
    }
}