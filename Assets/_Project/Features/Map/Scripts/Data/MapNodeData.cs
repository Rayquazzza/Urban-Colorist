using UnityEngine;

namespace Features.Map
{
    [CreateAssetMenu(menuName = "Urban Colorist/Map/Node Data", fileName = "MapNodeData")]
    public sealed class MapNodeData : ScriptableObject
    {
        [SerializeField] private string _nodeId;
        [SerializeField] private string _displayName;
        [SerializeField] private MapNodeType _nodeType = MapNodeType.Battle;
        [SerializeField] private string _encounterId;
        [SerializeField] private Sprite _icon;

        public string NodeId => string.IsNullOrWhiteSpace(_nodeId) ? name : _nodeId;
        public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? name : _displayName;
        public MapNodeType NodeType => _nodeType;
        public string EncounterId => _encounterId;
        public Sprite Icon => _icon;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_nodeId))
                _nodeId = name;
        }
    }
}