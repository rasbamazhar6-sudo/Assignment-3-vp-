using LeaveManagementSystem.Data;
using LeaveManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LeaveManagementSystem.Controllers
{
    [Authorize]
    public class LeaveController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LeaveController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Leave
        public async Task<IActionResult> Index()
        {
            IQueryable<LeaveModel> leaves = _context.Leaves.Include(l => l.Employee);
            
            // If user is Employee, show only their leaves
            if (User.IsInRole("Employee"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee != null)
                {
                    leaves = leaves.Where(l => l.EmployeeId == employee.EmployeeId);
                }
            }
            
            return View(await leaves.ToListAsync());
        }

        // GET: Leave/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var leave = await _context.Leaves
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(m => m.LeaveId == id);
            
            if (leave == null)
            {
                return NotFound();
            }

            // Check authorization
            if (User.IsInRole("Employee"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee == null || leave.EmployeeId != employee.EmployeeId)
                {
                    return Forbid();
                }
            }

            return View(leave);
        }

        // GET: Leave/Create
        public async Task<IActionResult> Create()
        {
            if (User.IsInRole("Employee"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee == null)
                {
                    TempData["ErrorMessage"] = "Employee profile not found. Please contact administrator.";
                    return RedirectToAction(nameof(Index));
                }
                ViewData["EmployeeId"] = employee.EmployeeId;
                ViewData["EmployeeName"] = employee.Name;
            }
            else
            {
                ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "Name");
            }
            
            ViewData["LeaveTypes"] = new SelectList(new[] { "Casual", "Sick", "Annual", "Emergency", "Maternity", "Paternity", "Unpaid" });
            
            return View();
        }

        // POST: Leave/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("LeaveId,EmployeeId,LeaveType,StartDate,EndDate,Reason,Status")] LeaveModel leave)
        {
            if (ModelState.IsValid)
            {
                // Validate dates
                if (leave.EndDate < leave.StartDate)
                {
                    ModelState.AddModelError("EndDate", "End date must be after start date.");
                    if (User.IsInRole("Employee"))
                    {
                        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                        if (employee != null)
                        {
                            ViewData["EmployeeId"] = employee.EmployeeId;
                            ViewData["EmployeeName"] = employee.Name;
                        }
                    }
                    else
                    {
                        ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "Name", leave.EmployeeId);
                    }
                    ViewData["LeaveTypes"] = new SelectList(new[] { "Casual", "Sick", "Annual", "Emergency", "Maternity", "Paternity", "Unpaid" });
                    return View(leave);
                }

                leave.CreatedDate = DateTime.Now;
                if (string.IsNullOrEmpty(leave.Status))
                {
                    leave.Status = "Pending";
                }

                _context.Add(leave);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Leave request submitted successfully!";
                return RedirectToAction(nameof(Index));
            }
            
            if (User.IsInRole("Employee"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee != null)
                {
                    ViewData["EmployeeId"] = employee.EmployeeId;
                    ViewData["EmployeeName"] = employee.Name;
                }
            }
            else
            {
                ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "Name", leave.EmployeeId);
            }
            ViewData["LeaveTypes"] = new SelectList(new[] { "Casual", "Sick", "Annual", "Emergency", "Maternity", "Paternity", "Unpaid" });
            
            return View(leave);
        }

        // GET: Leave/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var leave = await _context.Leaves.FindAsync(id);
            if (leave == null)
            {
                return NotFound();
            }

            // Authorization check
            if (User.IsInRole("Employee"))
            {
                // Employees can only edit their own pending leaves
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee == null || leave.EmployeeId != employee.EmployeeId)
                {
                    return Forbid();
                }
                if (leave.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "You can only edit pending leave requests.";
                    return RedirectToAction(nameof(Index));
                }
                ViewData["EmployeeId"] = employee.EmployeeId;
                ViewData["EmployeeName"] = employee.Name;
            }
            else
            {
                // Admin can edit any leave
                ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "Name", leave.EmployeeId);
            }
            
            ViewData["LeaveTypes"] = new SelectList(new[] { "Casual", "Sick", "Annual", "Emergency", "Maternity", "Paternity", "Unpaid" });
            ViewData["Statuses"] = new SelectList(new[] { "Pending", "Approved", "Rejected" }, leave.Status);
            
            return View(leave);
        }

        // POST: Leave/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LeaveId,EmployeeId,LeaveType,StartDate,EndDate,Reason,Status,CreatedDate")] LeaveModel leave)
        {
            if (id != leave.LeaveId)
            {
                return NotFound();
            }

            // Authorization check
            var existingLeave = await _context.Leaves.FindAsync(id);
            if (existingLeave == null)
            {
                return NotFound();
            }

            if (User.IsInRole("Employee"))
            {
                // Employees can only edit their own pending leaves
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee == null || existingLeave.EmployeeId != employee.EmployeeId)
                {
                    return Forbid();
                }
                if (existingLeave.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "You can only edit pending leave requests.";
                    return RedirectToAction(nameof(Index));
                }
                // Employees cannot change status or employee
                leave.Status = "Pending";
                leave.EmployeeId = existingLeave.EmployeeId;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Preserve CreatedDate
                    leave.CreatedDate = existingLeave.CreatedDate;
                    _context.Update(leave);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Leave updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LeaveExists(leave.LeaveId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            
            if (User.IsInRole("Employee"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee != null)
                {
                    ViewData["EmployeeId"] = employee.EmployeeId;
                    ViewData["EmployeeName"] = employee.Name;
                }
            }
            else
            {
                ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "Name", leave.EmployeeId);
            }
            ViewData["LeaveTypes"] = new SelectList(new[] { "Casual", "Sick", "Annual", "Emergency", "Maternity", "Paternity", "Unpaid" });
            ViewData["Statuses"] = new SelectList(new[] { "Pending", "Approved", "Rejected" }, leave.Status);
            
            return View(leave);
        }

        // GET: Leave/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var leave = await _context.Leaves
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(m => m.LeaveId == id);
            
            if (leave == null)
            {
                return NotFound();
            }

            // Authorization check
            if (User.IsInRole("Employee"))
            {
                // Employees can only cancel their own pending leaves
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee == null || leave.EmployeeId != employee.EmployeeId)
                {
                    return Forbid();
                }
                if (leave.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "You can only cancel pending leave requests.";
                    return RedirectToAction(nameof(Index));
                }
            }

            return View(leave);
        }

        // POST: Leave/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var leave = await _context.Leaves.FindAsync(id);
            if (leave == null)
            {
                return NotFound();
            }

            // Authorization check
            if (User.IsInRole("Employee"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);
                if (employee == null || leave.EmployeeId != employee.EmployeeId)
                {
                    return Forbid();
                }
                if (leave.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "You can only cancel pending leave requests.";
                    return RedirectToAction(nameof(Index));
                }
            }

            _context.Leaves.Remove(leave);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = User.IsInRole("Employee") ? "Leave request cancelled successfully!" : "Leave deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // POST: Leave/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id)
        {
            var leave = await _context.Leaves.FindAsync(id);
            if (leave != null)
            {
                leave.Status = "Approved";
                _context.Update(leave);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Leave approved successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Leave/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id)
        {
            var leave = await _context.Leaves.FindAsync(id);
            if (leave != null)
            {
                leave.Status = "Rejected";
                _context.Update(leave);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Leave rejected.";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool LeaveExists(int id)
        {
            return _context.Leaves.Any(e => e.LeaveId == id);
        }
    }
}
