using System;
using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The coat one creature wears on a continent (round C3-A2): the same model and clips in other maps, so a creature the
    /// player knows reads as at home on snow. Looks only: its numbers stay those of its definition.
    /// </summary>
    [Serializable]
    public sealed class CreatureCoat
    {
        [SerializeField] private EnemyDefinition _enemy;
        [SerializeField] private ModelArtDefinition _art;

        public EnemyDefinition Enemy => _enemy;
        public ModelArtDefinition Art => _art;
    }
}
