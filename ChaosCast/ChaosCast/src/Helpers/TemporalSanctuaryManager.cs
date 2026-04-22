using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public class TemporalSanctuary
    {
        public Vec3d Position { get; set; }
        public double Radius { get; set; }
        public DateTime ExpirationTime { get; set; }
        public string CreatorViewer { get; set; }
        public string TargetPlayer { get; set; }

        public bool IsExpired => DateTime.UtcNow >= ExpirationTime;

        public bool IsPlayerInSanctuary(Vec3d playerPos)
        {
            return Position.DistanceTo(playerPos) <= Radius;
        }
    }

    public static class TemporalSanctuaryManager
    {
        private static List<TemporalSanctuary> activeSanctuaries = new List<TemporalSanctuary>();
        private static long lastUpdateGameTick = 0;

        public static void CreateSanctuary(Vec3d position, double radius, double durationSeconds, string creatorViewer, string targetPlayer)
        {
            var sanctuary = new TemporalSanctuary
            {
                Position = position,
                Radius = radius,
                ExpirationTime = DateTime.UtcNow.AddSeconds(durationSeconds),
                CreatorViewer = creatorViewer,
                TargetPlayer = targetPlayer
            };

            activeSanctuaries.Add(sanctuary);
        }

        public static void UpdateSanctuaries(ICoreServerAPI sapi)
        {
            if (sapi.World.ElapsedMilliseconds - lastUpdateGameTick < 1000)
            {
                return;
            }
            lastUpdateGameTick = sapi.World.ElapsedMilliseconds;

            activeSanctuaries.RemoveAll(s => s.IsExpired);

            foreach (var sanctuary in activeSanctuaries)
            {
                foreach (var player in sapi.World.AllOnlinePlayers)
                {
                    if (player is IServerPlayer serverPlayer && serverPlayer.Entity != null)
                    {
                        if (sanctuary.IsPlayerInSanctuary(serverPlayer.Entity.Pos.XYZ))
                        {
                            TemporalStabilityHelper.RestoreStability(serverPlayer, 0.02, sapi);
                        }
                    }
                }
            }
        }

        public static void SpawnSanctuaryParticles(Vec3d position, double radius, ICoreServerAPI sapi)
        {
            for (int i = 0; i < 20; i++)
            {
                double angle = (i / 20.0) * Math.PI * 2;
                double x = position.X + Math.Cos(angle) * radius;
                double z = position.Z + Math.Sin(angle) * radius;
                double y = position.Y + 0.5;

                var particlePos = new Vec3d(x, y, z);

                sapi.World.SpawnParticles(new SimpleParticleProperties()
                {
                    MinPos = particlePos.AddCopy(-0.2, 0, -0.2),
                    AddPos = new Vec3d(0.4, 2.0, 0.4),
                    MinVelocity = new Vec3f(0f, 0.1f, 0f),
                    AddVelocity = new Vec3f(0f, 0.2f, 0f),
                    MinSize = 0.3f,
                    MaxSize = 0.5f,
                    GravityEffect = -0.1f,
                    LifeLength = 2.0f,
                    MinQuantity = 2,
                    AddQuantity = 3,
                    Color = ColorUtil.ToRgba(100, 200, 255, 150),
                    ParticleModel = EnumParticleModel.Cube,
                    ShouldDieInLiquid = false
                });
            }
        }

        public static int GetActiveSanctuaryCount()
        {
            return activeSanctuaries.Count(s => !s.IsExpired);
        }

        public static void ClearAllSanctuaries()
        {
            activeSanctuaries.Clear();
        }
    }
}
