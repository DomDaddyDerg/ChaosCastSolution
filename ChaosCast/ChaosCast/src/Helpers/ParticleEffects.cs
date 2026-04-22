using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public enum ParticleType
    {
        Void,
        Astral,
        Fire,
        Steam,
        Teleport,
        Heal,
        Poison,
        Hostile,
        Friendly,
        Boss,
        Anvil,
        Earthquake,
        Meteor
    }

    public static class ParticleEffects
    {
        private static readonly Dictionary<ParticleType, ParticleDef> ParticleMap = new()
        {
            [ParticleType.Void] = new(
                Spread: 0.5, Height: 2.0, VelSpread: 0.2f, VelUp: 0.5f,
                MinSize: 0.3f, MaxSize: 0.8f, Gravity: -0.1f, Life: 1.5f,
                MinQty: 20, AddQty: 30, R: 20, G: 20, B: 80, A: 200),

            [ParticleType.Astral] = new(
                Spread: 0.5, Height: 2.0, VelSpread: 0.2f, VelUp: 0.5f,
                MinSize: 0.3f, MaxSize: 0.8f, Gravity: -0.3f, Life: 2.0f,
                MinQty: 30, AddQty: 40, R: 100, G: 200, B: 255, A: 200),

            [ParticleType.Fire] = new(
                Spread: 0.3, Height: 0.8, VelSpread: 0.1f, VelUp: 0.5f,
                MinSize: 0.3f, MaxSize: 0.6f, Gravity: -0.2f, Life: 1.0f,
                MinQty: 25, AddQty: 25, R: 255, G: 100, B: 50, A: 255),

            [ParticleType.Steam] = new(
                Spread: 0.3, Height: 1.0, VelSpread: 0.2f, VelUp: 0.3f,
                MinSize: 0.5f, MaxSize: 1.0f, Gravity: -0.3f, Life: 1.5f,
                MinQty: 30, AddQty: 40, R: 200, G: 255, B: 220, A: 200),

            [ParticleType.Teleport] = new(
                Spread: 0.5, Height: 2.0, VelSpread: 0.3f, VelUp: 0.5f,
                MinSize: 0.2f, MaxSize: 0.5f, Gravity: -0.2f, Life: 1.5f,
                MinQty: 30, AddQty: 40, R: 50, G: 200, B: 255, A: 200),

            [ParticleType.Heal] = new(
                Spread: 0.3, Height: 1.5, VelSpread: 0.1f, VelUp: 0.3f,
                MinSize: 0.2f, MaxSize: 0.4f, Gravity: -0.15f, Life: 1.5f,
                MinQty: 20, AddQty: 30, R: 50, G: 255, B: 50, A: 200),

            [ParticleType.Poison] = new(
                Spread: 0.3, Height: 1.5, VelSpread: 0.1f, VelUp: 0.1f,
                MinSize: 0.1f, MaxSize: 0.3f, Gravity: -0.05f, Life: 2.0f,
                MinQty: 15, AddQty: 25, R: 80, G: 180, B: 30, A: 180),

            [ParticleType.Hostile] = new(
                Spread: 0.5, Height: 1.0, VelSpread: 0.2f, VelUp: 0.2f,
                MinSize: 0.2f, MaxSize: 0.4f, Gravity: 0.1f, Life: 1.0f,
                MinQty: 20, AddQty: 30, R: 0, G: 0, B: 180, A: 150),

            [ParticleType.Friendly] = new(
                Spread: 0.5, Height: 0.5, VelSpread: 0.1f, VelUp: 0.1f,
                MinSize: 0.2f, MaxSize: 0.4f, Gravity: -0.05f, Life: 1.5f,
                MinQty: 15, AddQty: 20, R: 180, G: 255, B: 100, A: 200),

            [ParticleType.Boss] = new(
                Spread: 1.0, Height: 2.0, VelSpread: 0.3f, VelUp: 0.5f,
                MinSize: 0.3f, MaxSize: 0.7f, Gravity: -0.1f, Life: 2.0f,
                MinQty: 40, AddQty: 40, R: 80, G: 0, B: 200, A: 220),

            [ParticleType.Anvil] = new(
                Spread: 0.3, Height: 0.5, VelSpread: 0.3f, VelUp: 0.3f,
                MinSize: 0.1f, MaxSize: 0.2f, Gravity: 0.3f, Life: 0.5f,
                MinQty: 15, AddQty: 25, R: 255, G: 200, B: 50, A: 255),

            [ParticleType.Earthquake] = new(
                Spread: 3.0, Height: 0.5, VelSpread: 0.5f, VelUp: 0.5f,
                MinSize: 0.3f, MaxSize: 0.8f, Gravity: 0.5f, Life: 1.5f,
                MinQty: 40, AddQty: 60, R: 120, G: 100, B: 80, A: 180),

            [ParticleType.Meteor] = new(
                Spread: 0.5, Height: 3.0, VelSpread: 0.3f, VelUp: -2.0f,
                MinSize: 0.2f, MaxSize: 0.5f, Gravity: 0.8f, Life: 1.0f,
                MinQty: 30, AddQty: 50, R: 255, G: 150, B: 50, A: 255),
        };

        public static void Spawn(ParticleType type, Vec3d position, ICoreServerAPI sapi)
        {
            try
            {
                if (!ParticleMap.TryGetValue(type, out var def)) return;

                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-def.Spread, 0, -def.Spread),
                    AddPos = new Vec3d(def.Spread * 2, def.Height, def.Spread * 2),
                    MinVelocity = new Vec3f(-def.VelSpread, def.VelUp, -def.VelSpread),
                    AddVelocity = new Vec3f(def.VelSpread * 2, Math.Abs(def.VelUp) * 0.5f, def.VelSpread * 2),
                    MinSize = def.MinSize,
                    MaxSize = def.MaxSize,
                    GravityEffect = def.Gravity,
                    LifeLength = def.Life,
                    MinQuantity = def.MinQty,
                    AddQuantity = def.AddQty,
                    Color = ColorUtil.ToRgba(def.A, def.R, def.G, def.B),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = def.Gravity > 0
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning {0} particles: {1}", type, ex.Message);
            }
        }

        public static void SpawnAtPlayer(ParticleType type, IServerPlayer player, ICoreServerAPI sapi)
        {
            Spawn(type, player.Entity.Pos.XYZ, sapi);
        }

        public static void SpawnCustom(Vec3d position, int r, int g, int b, int a, float size, int quantity, float gravity, float life, ICoreServerAPI sapi)
        {
            try
            {
                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = position.AddCopy(-0.5, 0, -0.5),
                    AddPos = new Vec3d(1.0, 1.5, 1.0),
                    MinVelocity = new Vec3f(-0.2f, 0.2f, -0.2f),
                    AddVelocity = new Vec3f(0.4f, 0.4f, 0.4f),
                    MinSize = size * 0.5f,
                    MaxSize = size,
                    GravityEffect = gravity,
                    LifeLength = life,
                    MinQuantity = quantity / 2,
                    AddQuantity = quantity / 2,
                    Color = ColorUtil.ToRgba(a, r, g, b),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = gravity > 0
                });
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Error spawning custom particles: {0}", ex.Message);
            }
        }

        private record ParticleDef(
            double Spread, double Height,
            float VelSpread, float VelUp,
            float MinSize, float MaxSize,
            float Gravity, float Life,
            int MinQty, int AddQty,
            int R, int G, int B, int A);
    }
}
