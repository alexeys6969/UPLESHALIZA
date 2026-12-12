using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Context;
using Server.DTO.Assignments;
using Server.Models;
using System.Diagnostics.CodeAnalysis;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/coursework-assignments")]
    public class CourseworkAssignmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public CourseworkAssignmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/coursework-assignments
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var assignments = await _context.CourseworkAssignments
                .AsNoTracking()
                .ToListAsync();

            return Ok(assignments);
        }

        // GET: api/coursework-assignments/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var assignment = await _context.CourseworkAssignments
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.AssignmentId == id);

            if (assignment == null)
                return NotFound(new { message = "Задание не найдено" });
            return Ok(assignment);
        }

        // GET: api/coursework-assignments/teacher/2
        [HttpGet("teacher/{teacherId}")]
        public async Task<IActionResult> GetByTeacher(int teacherId)
        {
            var assignments = await _context.CourseworkAssignments
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId)
                .ToListAsync();
            return Ok(assignments);
        }

        // POST: api/coursework-assignments
        [HttpPost]
        public async Task<IActionResult> Create(CreateAssignmentDto dto)
        {
            var assignment = new CourseworkAssignment
            {
                TeacherId = dto.TeacherId,
                DisciplineId = dto.DisciplineId,
                Title = dto.Title,
                Description = dto.Description,
                DeadlineAt = dto.DeadlineAt,
                CreatedAt = DateTime.UtcNow
            };
            _context.CourseworkAssignments.Add(assignment);
            await _context.SaveChangesAsync();
            return CreatedAtAction(
                nameof(GetById),
                new { id = assignment.AssignmentId },
                assignment);
        }

        // PUT: api/coursework-assignments/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UpdateAssignmentDto dto)
        {
            var assignment = await _context.CourseworkAssignments.FindAsync(id);

            if (assignment == null)
                return NotFound(new { message = "Задание не найдено" });

            assignment.TeacherId = dto.TeacherId;
            assignment.DisciplineId = dto.DisciplineId;
            assignment.Title = dto.Title;
            assignment.Description = dto.Description;
            assignment.DeadlineAt = dto.DeadlineAt;

            await _context.SaveChangesAsync();

            return Ok(assignment);
        }

        // DELETE: api/coursework-assignments/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var assignment = await _context.CourseworkAssignments
                .Include(x => x.Submissions)
                .FirstOrDefaultAsync(x => x.AssignmentId == id);

            if (assignment == null)
                return NotFound(new { message = "Задание не найдено" });

            if (assignment.Submissions.Any())
            {
                return Conflict(new
                {
                    message = "Нельзя удалить задание, у которого есть отправленные работы"
                });
            }

            _context.CourseworkAssignments.Remove(assignment);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // GET: api/coursework-assignments/5/submissions
        [HttpGet("{id}/submissions")]
        public async Task<IActionResult> GetSubmissions(int id)
        {
            var exists = await _context.CourseworkAssignments
                .AnyAsync(x => x.AssignmentId == id);

            if (!exists)
                return NotFound(new { message = "Задание не найдено" });

            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Where(x => x.AssignmentId == id)
                .ToListAsync();

            return Ok(submissions);
        }
    }
}
