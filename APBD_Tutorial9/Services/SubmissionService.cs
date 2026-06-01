using APBD_Tutorial9.Data;
using APBD_Tutorial9.DTOs;
using APBD_Tutorial9.Models;
using Microsoft.EntityFrameworkCore;

namespace APBD_Tutorial9.Services;

public class SubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Success, string? Error, int? StatusCode, SubmissionDto? Data)> CreateSubmissionAsync(CreateSubmissionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl))
        {
            return (false, "RepositoryUrl cannot be blank.", 400, null);
        }

        if (!dto.RepositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "RepositoryUrl must start with https://.", 400, null);
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);

        if (student == null)
        {
            return (false, $"Student with id {dto.StudentId} does not exist.", 404, null);
        }

        if (!student.IsActive)
        {
            return (false, "Student is not active.", 400, null);
        }

        var assignment = await _context.Assignments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);

        if (assignment == null)
        {
            return (false, $"Assignment with id {dto.AssignmentId} does not exist.", 404, null);
        }

        if (!assignment.IsPublished)
        {
            return (false, "Assignment is not published.", 400, null);
        }

        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));

        if (!isEnrolled)
        {
            return (false, "Student is not actively enrolled in this assignment course.", 400, null);
        }

        var alreadySubmitted = await _context.Submissions.AnyAsync(s =>
            s.StudentId == dto.StudentId &&
            s.AssignmentId == dto.AssignmentId);

        if (alreadySubmitted)
        {
            return (false, "Student already submitted this assignment.", 409, null);
        }

        var now = DateTime.Now;

        var submission = new Submission
        {
            StudentId = dto.StudentId,
            AssignmentId = dto.AssignmentId,
            RepositoryUrl = dto.RepositoryUrl,
            SubmittedAt = now,
            Status = assignment.IsOverdue(now) ? "Late" : "Submitted"
        };

        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        var result = await GetSubmissionDtoAsync(submission.SubmissionId);

        return (true, null, null, result);
    }

    public async Task<(bool Success, string? Error, int? StatusCode, SubmissionDto? Data)> GradeSubmissionAsync(
        int idSubmission,
        GradeSubmissionDto dto)
    {
        var submission = await _context.Submissions
            .Include(s => s.Student)
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission == null)
        {
            return (false, $"Submission with id {idSubmission} does not exist.", 404, null);
        }

        if (dto.Score < 0)
        {
            return (false, "Score cannot be lower than 0.", 400, null);
        }

        if (dto.Score > submission.Assignment.MaxPoints)
        {
            return (false, $"Score cannot be higher than max points: {submission.Assignment.MaxPoints}.", 400, null);
        }

        // Change Tracker demo:
        // entity was loaded by EF, now we change it and SaveChangesAsync tracks updates
        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        var result = await GetSubmissionDtoAsync(submission.SubmissionId);

        return (true, null, null, result);
    }

    public async Task<(bool Success, string? Error, int? StatusCode)> DeleteSubmissionAsync(int idSubmission)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission == null)
        {
            return (false, $"Submission with id {idSubmission} does not exist.", 404);
        }

        if (submission.Status == "Graded")
        {
            return (false, "Graded submission cannot be deleted.", 400);
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return (true, null, null);
    }

    private async Task<SubmissionDto?> GetSubmissionDtoAsync(int idSubmission)
    {
        return await _context.Submissions
            .AsNoTracking()
            .Where(s => s.SubmissionId == idSubmission)
            .Select(s => new SubmissionDto
            {
                SubmissionId = s.SubmissionId,
                Student = s.Student.FirstName + " " + s.Student.LastName,
                Assignment = s.Assignment.Title,
                RepositoryUrl = s.RepositoryUrl,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback
            })
            .FirstOrDefaultAsync();
    }
}