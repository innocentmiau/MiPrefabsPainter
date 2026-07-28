using System;
using UnityEditor;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // A scene object remembered in a project asset. Ordinary object fields cannot
    // do this, which is why the spawn parent lives in session state and clears
    // every restart. A GlobalObjectId survives restarts, so the one reference that
    // is tedious to keep reassigning does not have to be.
    //
    // Resolving one is slow, so the result is cached and only looked up again when
    // the stored id changes or something invalidates it.
    [Serializable]
    public class SceneObjectReference
    {

        [SerializeField] private string globalObjectId = string.Empty;

        [NonSerialized] private Transform _resolved;
        [NonSerialized] private string _resolvedFrom;
        [NonSerialized] private bool _hasResolved;

        public bool IsAssigned => !string.IsNullOrEmpty(globalObjectId);

        public Transform Value
        {
            get => Resolve();
            set => Assign(value);
        }

        // Call when the scene under the reference may have changed, so a root that
        // was not loaded when it was first asked for gets another chance.
        public void Invalidate()
        {
            _hasResolved = false;
            _resolved = null;
        }

        private Transform Resolve()
        {
            if (_hasResolved && _resolvedFrom == globalObjectId && _resolved) return _resolved;
            if (!IsAssigned) return null;

            _resolvedFrom = globalObjectId;
            _hasResolved = true;
            _resolved = null;

            if (!GlobalObjectId.TryParse(globalObjectId, out GlobalObjectId parsed)) return null;

            _resolved = (GlobalObjectId.GlobalObjectIdentifierToObjectSlow(parsed) as GameObject)?.transform;
            return _resolved;
        }

        private void Assign(Transform value)
        {
            globalObjectId = value ? GlobalObjectId.GetGlobalObjectIdSlow(value.gameObject).ToString() : string.Empty;
            _resolvedFrom = globalObjectId;
            _resolved = value;
            _hasResolved = true;
        }
    }
}
