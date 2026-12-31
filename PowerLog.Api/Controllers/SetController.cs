using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PowerLog.Api.Extensions;
using PowerLog.Core.Contracts.IServices;
using PowerLog.Core.DTOs.Set;

namespace PowerLog.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/workouts/{workoutId}/exercises/{workoutExerciseId}/sets")]
    public class SetsController : ControllerBase
    {
        private readonly ISetService setService;

        public SetsController(ISetService setService)
        {
            this.setService = setService;
        }

        [HttpPost]
        public async Task<ActionResult<SetDto>> Add(Guid workoutId, Guid workoutExerciseId, CreateSetDto dto, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var set = await setService.AddAsync(workoutId, workoutExerciseId, dto, userId, cancellationToken);

            return CreatedAtAction(nameof(WorkoutsController.GetById), "Workouts", new { id = workoutId }, set);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<SetDto>> Update(Guid workoutId, Guid workoutExerciseId, Guid id, UpdateSetDto dto, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            var set = await setService.UpdateAsync(workoutId, workoutExerciseId, id, dto, userId, cancellationToken);
            return Ok(set);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid workoutId, Guid workoutExerciseId, Guid id, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            await setService.DeleteAsync(workoutId, workoutExerciseId, id, userId, cancellationToken);
            return NoContent();
        }
    }
}
