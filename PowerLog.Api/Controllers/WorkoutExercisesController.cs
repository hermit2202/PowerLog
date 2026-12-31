using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerLog.Api.Extensions;
using PowerLog.Core.Contracts.IServices;
using PowerLog.Core.DTOs.WorkoutExercise;

namespace PowerLog.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/workouts/{workoutId}/exercises")]
    public class WorkoutExercisesController : ControllerBase
    {
        private readonly IWorkoutExerciseService workoutExerciseService;

        public WorkoutExercisesController(IWorkoutExerciseService workoutExerciseService)
        {
            this.workoutExerciseService = workoutExerciseService;
        }

        [HttpPost]
        public async Task<ActionResult<WorkoutExerciseDto>> Add(Guid workoutId, CreateWorkoutExerciseDto dto, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var workoutExercise = await workoutExerciseService.AddAsync(workoutId, dto, userId, cancellationToken);

            return CreatedAtAction(nameof(WorkoutsController.GetById), "Workouts", new { id = workoutId }, workoutExercise);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid workoutId, Guid id, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            await workoutExerciseService.DeleteAsync(workoutId, id, userId, cancellationToken);
            return NoContent();
        }
    }
}
