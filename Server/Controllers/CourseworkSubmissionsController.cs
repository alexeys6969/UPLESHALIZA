using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Context;
using Server.DTO.Submissions;
using Server.Models;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/coursework-submissions")]
    public class CourseworkSubmissionsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CourseworkSubmissionsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/coursework-submissions
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .ToListAsync();

            return Ok(submissions);
        }

        // GET: api/coursework-submissions/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var submission = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Include(x => x.AIReviews)
                .FirstOrDefaultAsync(x => x.SubmissionId == id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            return Ok(submission);
        }

        // GET: api/coursework-submissions/student/10
        [HttpGet("student/{studentId}")]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Where(x => x.StudentId == studentId)
                .ToListAsync();

            return Ok(submissions);
        }

        // GET: api/coursework-submissions/assignment/5
        [HttpGet("assignment/{assignmentId}")]
        public async Task<IActionResult> GetByAssignment(int assignmentId)
        {
            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Where(x => x.AssignmentId == assignmentId)
                .ToListAsync();

            return Ok(submissions);
        }

        // POST: api/coursework-submissions
        [HttpPost]
        public async Task<IActionResult> Create(
            CreateSubmissionDto dto)
        {
            var assignmentExists = await _context.CourseworkAssignments
                .AnyAsync(x => x.AssignmentId == dto.AssignmentId);

            if (!assignmentExists)
                return BadRequest(new { message = "Задание не найдено" });

            var submission = new CourseworkSubmission
            {
                AssignmentId = dto.AssignmentId,
                StudentId = dto.StudentId,
                FilePath = dto.FilePath,
                SubmittedAt = dto.FilePath == null ? null : DateTime.UtcNow,
                Status = dto.FilePath == null ? "NotSubmitted" : "Submitted",
                VersionNumber = 1,
                CreatedAt = DateTime.UtcNow
            };

            _context.CourseworkSubmissions.Add(submission);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = submission.SubmissionId },
                submission
            );
        }

        // PUT: api/coursework-submissions/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            int id,
            UpdateSubmissionDto dto)
        {
            var submission = await _context.CourseworkSubmissions
                .FindAsync(id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            submission.Status = dto.Status;
            submission.FilePath = dto.FilePath;
            submission.TeacherComment = dto.TeacherComment;

            await _context.SaveChangesAsync();

            return Ok(submission);
        }

        // PATCH: api/coursework-submissions/5/grade
        [HttpPatch("{id}/grade")]
        public async Task<IActionResult> UpdateGrade(
            int id,
            UpdateGradeDto dto)
        {
            var submission = await _context.CourseworkSubmissions
                .FindAsync(id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            submission.Grade = dto.Grade;
            submission.Status = "Graded";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Оценка успешно выставлена",
                submission.Grade,
                submission.Status
            });
        }

        // PATCH: api/coursework-submissions/5/status
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateStatus(
            int id,
            [FromBody] string status)
        {
            var submission = await _context.CourseworkSubmissions
                .FindAsync(id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            var allowedStatuses = new[]
            {
            "NotSubmitted",
            "Submitted",
            "AIReview",
            "TeacherReview",
            "RevisionRequired",
            "Graded"
        };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest(new
                {
                    message = "Недопустимый статус"
                });
            }

            submission.Status = status;

            await _context.SaveChangesAsync();

            return Ok(submission);
        }

        // DELETE: api/coursework-submissions/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var submission = await _context.CourseworkSubmissions
                .Include(x => x.AIReviews)
                .FirstOrDefaultAsync(x => x.SubmissionId == id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            if (submission.AIReviews.Any())
            {
                return Conflict(new
                {
                    message = "Сначала необходимо удалить связанные проверки ИИ"
                });
            }

            _context.CourseworkSubmissions.Remove(submission);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
