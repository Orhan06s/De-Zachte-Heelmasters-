using De_zachte_heelmeester.Models;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// The planning of the logged-in specialist for one day. SpecialistFound is false when the user has the role Specialist
/// but no employee details, then Items is empty and the controller returns 404 with a message.
/// </summary>
public record PlanningResult(bool SpecialistFound, List<PlanningItemResponse> Items);
