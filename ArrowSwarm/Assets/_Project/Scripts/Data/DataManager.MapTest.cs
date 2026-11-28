namespace ArrowSwarm.Data
{
    using UnityEngine;

    /// <summary>Shields persistent progress while the gameplay sandbox uses its own player state.</summary>
    public partial class DataManager
    {
        private bool _mapTestSession;

        internal void BeginMapTest()
        {
            if (_mapTestSession) return;
            _playerData = _playerData == null
                ? TryLoadKey(SAVE_KEY) ?? TryLoadKey(BACKUP_KEY) ?? PlayerData.CreateDefault()
                : JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(_playerData));
            _mapTestSession = true;
        }
    }
}
