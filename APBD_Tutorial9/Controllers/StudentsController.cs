using APBD_Tutorial9.Data;
using APBD_Tutorial9.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APBD_Tutorial9.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;

    public StudentsController(UniversityTasksDbContext context)
    {
        _context = context;
    }

    [HttpGet("{idStudent:int}/dashboard")]
    public async Task<ActionResult<StudentDashboardDto>> GetStudentDashboard(int idStudent)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Where(s => s.StudentId == idStudent)
            .Select(s => new StudentDashboardDto
            {
                StudentId = s.StudentId,
                IndexNumber = s.IndexNumber,
                FullName = s.FullName,
                IsActive = s.IsActive,

                Enrollments = s.Enrollments
                    .Select(e => new StudentEnrollmentDto
                    {
                        EnrollmentId = e.EnrollmentId,
                        CourseCode = e.Course.Code,
                        CourseName = e.Course.Name,
                        Status = e.Status
                    })
                    .ToList(),

                Submissions = s.Submissions
                    .Select(sub => new StudentSubmissionDto
                    {
                        SubmissionId = sub.SubmissionId,
                        AssignmentTitle = sub.Assignment.Title,
                        CourseCode = sub.Assignment.Course.Code,
                        RepositoryUrl = sub.RepositoryUrl,
                        Status = sub.Status,
                        Score = sub.Score
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (student == null)
        {
            return NotFound($"Student with id {idStudent} does not exist.");
        }

        return Ok(student);
    }
}