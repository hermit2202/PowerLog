using System.ComponentModel.DataAnnotations;
using PowerLog.Core.DTOs.Set;

namespace PowerLog.Core.DTOs.WorkoutExercise
{
    public class CreateWorkoutExerciseDto
    {
        [Required]
        public Guid ExerciseId { get; set; }

        public List<CreateSetDto> Sets { get; set; } = new List<CreateSetDto>();
    }
}
