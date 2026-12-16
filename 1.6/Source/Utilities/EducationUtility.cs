using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProgressionEducation;

public static class EducationUtility
{
    public static List<ClassSubjectLogic> GetAvailableSubjectLogics(StudyGroup studyGroup)
    {
        var logics = new List<ClassSubjectLogic>();
        foreach (var type in typeof(ClassSubjectLogic).AllSubclasses())
        {
            if (type.IsAbstract) continue;
            var logic = (ClassSubjectLogic)Activator.CreateInstance(type, [studyGroup]);
            if (logic.IsEnabled)
            {
                logics.Add(logic);
            }
        }
        return logics;
    }

    public static bool CanAttendClass(this Pawn pawn)
    {
        return pawn is
        {
            Spawned: true,
            DeadOrDowned: false,
            InMentalState: false,
            Drafted: false,
            Deathresting: false,
            DevelopmentalStage: >= DevelopmentalStage.Child,
        };
    }


    public static List<IntVec3> GetWaypointsInFrontOfBoard(this Thing board, Pawn pawn)
    {
        var map = board.Map;
        return board.OccupiedRect()
            .Select(cell => cell + board.Rotation.FacingCell)
            .SelectMany(forward => new[]
            {
                forward,
                forward + board.Rotation.RighthandCell,
                forward - board.Rotation.RighthandCell,
            })
            .Where(c => c.InBounds(map)
                        && !c.HasBlockingBuilding(map)
                        && c.Walkable(map)
                        && pawn.CanReach(c, PathEndMode.OnCell,
                            Danger.Deadly))
            .ToList();
    }

    public static bool HasBlockingBuilding(this IntVec3 cell, Map map)
    {
        var building = cell.GetFirstBuilding(map);
        return building != null
               && building.def.passability != Traversability.Standable
               && building.def != ThingDefOf.HiddenConduit;
    }

    public static bool HasBellOnMap(Map map, bool checkForPower)
    {
        return map != null
               && CompBell.AllBells
                   .Any(b => b.parent.Map == map
                             && (!checkForPower || !b.ShouldRingAutomatically || b.IsPowered));
    }

    public static bool IsSchoolDesk(this ThingDef def)
    {
        return def.HasComp(typeof(CompSchoolDesk));
    }

    // wrapper for PawnCanStartOrContinueGathering - allows slaves to teach and attend
    // did this instead of harmony on PawnCanStartOrContinueGathering so as to have smaller footprint - nox

    public static bool PawnCanAttendGathering(Pawn pawn)
    {
        if (pawn.IsSlaveOfColony)
        {
            // CanAttendClass: spawned, conscious, awake-enough, not drafted,
            // no mental break, not deathresting, child or older
            if (!pawn.CanAttendClass()) return false;
            if (pawn.needs?.food is { Starving: true }) return false;
            if (pawn.needs?.rest is { CurCategory: >= RestCategory.Exhausted }) return false;
            if (pawn.health?.hediffSet is { } hs && hs.BleedRateTotal > 0f) return false;
            return true;
        }

        return GatheringsUtility.PawnCanStartOrContinueGathering(pawn);
    }
}
