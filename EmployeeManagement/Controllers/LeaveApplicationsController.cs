using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EmployeeManagement.Data;
using EmployeeManagement.Models;

namespace EmployeeManagement.Controllers
{
    public class LeaveApplicationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LeaveApplicationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ===============================
        // 🔧 COMMON QUERY (REUSABLE)
        // ===============================
        private IQueryable<LeaveApplication> GetLeaveQuery()
        {
            return _context.LeaveApplications
                .Include(l => l.Duration)
                .Include(l => l.Employee)
                .Include(l => l.LeaveType)
                .Include(l => l.Status);
        }

        // ===============================
        // 🔵 Awaiting Approval
        // ===============================
        public async Task<IActionResult> Index()
        {
            var data = await GetLeaveQuery()
                .Where(l => l.Status != null && l.Status.Code == "AwaitingApproval")
                .ToListAsync();

            return View(data);
        }

        // ===============================
        // 🟢 Approved List
        // ===============================
        public async Task<IActionResult> ApprovedList()
        {
            var data = await GetLeaveQuery()
                .Where(l => l.Status != null && l.Status.Code == "Approved")
                .ToListAsync();

            return View("Index", data);
        }

        // ===============================
        // 🔴 Rejected List
        // ===============================
        public async Task<IActionResult> RejectedList()
        {
            var data = await GetLeaveQuery()
                .Where(l => l.Status != null && l.Status.Code == "Rejected")
                .ToListAsync();

            return View("Index", data);
        }

        // ===============================
        // DETAILS
        // ===============================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var leave = await GetLeaveQuery()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (leave == null) return NotFound();

            return View(leave);
        }

        // ===============================
        // APPROVE PAGE
        // ===============================
        public async Task<IActionResult> ApproveLeave(int? id)
        {
            if (id == null) return NotFound();

            var leave = await GetLeaveQuery()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (leave == null) return NotFound();

            return View(leave);
        }

        // ===============================
        // APPROVE / REJECT
        // ===============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveLeave(int id, string actionType)
        {
            var leave = await _context.LeaveApplications.FindAsync(id);
            if (leave == null) return NotFound();

            string statusCode = actionType == "Approve" ? "Approved" : "Rejected";

            var status = await _context.SystemCodeDetails
                .Include(x => x.SystemCode)
                .FirstOrDefaultAsync(x =>
                    x.SystemCode.Code == "LeaveApplicationStatus" &&
                    x.Code == statusCode);

            if (status == null)
                return BadRequest("Status not found in DB");

            // ✅ Update Status
            leave.StatusId = status.Id;

            // ✅ If Approved
            if (statusCode == "Approved")
            {
                leave.ApprovedOn = DateTime.Now;
                leave.ApprovedById = User.Identity?.Name ?? "Admin";
            }

            leave.ModifiedOn = DateTime.Now;
            leave.ModifiedById = User.Identity?.Name ?? "Admin";

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // CREATE
        // ===============================
        public IActionResult Create()
        {
            LoadDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LeaveApplication leaveApplication)
        {
            var status = await _context.SystemCodeDetails
                .Include(x => x.SystemCode)
                .FirstOrDefaultAsync(x =>
                    x.SystemCode.Code == "LeaveApplicationStatus" &&
                    x.Code == "AwaitingApproval");

            if (status == null)
                return BadRequest("AwaitingApproval not found in DB");

            if (ModelState.IsValid)
            {
                leaveApplication.StatusId = status.Id;
                leaveApplication.CreatedOn = DateTime.Now;
                leaveApplication.CreatedById = User.Identity?.Name ?? "System";

                _context.Add(leaveApplication);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            LoadDropdowns(leaveApplication);
            return View(leaveApplication);
        }

        // ===============================
        // EDIT
        // ===============================
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var leave = await _context.LeaveApplications.FindAsync(id);
            if (leave == null) return NotFound();

            LoadDropdowns(leave);
            return View(leave);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, LeaveApplication leaveApplication)
        {
            if (id != leaveApplication.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var existing = await _context.LeaveApplications.FindAsync(id);
                if (existing == null) return NotFound();

                existing.EmployeeId = leaveApplication.EmployeeId;
                existing.LeaveTypeId = leaveApplication.LeaveTypeId;
                existing.DurationId = leaveApplication.DurationId;

                existing.ModifiedOn = DateTime.Now;
                existing.ModifiedById = User.Identity?.Name ?? "System";

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            LoadDropdowns(leaveApplication);
            return View(leaveApplication);
        }

        // ===============================
        // DELETE
        // ===============================
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var leave = await GetLeaveQuery()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (leave == null) return NotFound();

            return View(leave);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var leave = await _context.LeaveApplications.FindAsync(id);

            if (leave != null)
            {
                _context.LeaveApplications.Remove(leave);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // ===============================
        // DROPDOWN
        // ===============================
        private void LoadDropdowns(LeaveApplication? leave = null)
        {
            ViewData["EmployeeId"] = new SelectList(
                _context.Employees,
                "Id",
                "FullName",
                leave?.EmployeeId
            );

            ViewData["LeaveTypeId"] = new SelectList(
                _context.LeaveTypes,
                "Id",
                "Name",
                leave?.LeaveTypeId
            );

            ViewData["DurationId"] = new SelectList(
                _context.SystemCodeDetails
                    .Include(x => x.SystemCode)
                    .Where(x => x.SystemCode.Code == "LeaveApplication"),
                "Id",
                "Description",
                leave?.DurationId
            );
        }

        private bool LeaveApplicationExists(int id)
        {
            return _context.LeaveApplications.Any(e => e.Id == id);
        }
    }
}