using LeaveManagementSystem.Data;
using LeaveManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LeaveManagementSystem.Controllers
{
    [Authorize(Roles = "Employee")]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProfileController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Profile
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees
                .Include(e => e.Leaves)
                .FirstOrDefaultAsync(e => e.IdentityUserId == userId);

            if (employee == null)
            {
                TempData["ErrorMessage"] = "Employee profile not found. Please contact administrator.";
                return RedirectToAction("Index", "Home");
            }

            return View(employee);
        }

        // GET: Profile/Edit
        public async Task<IActionResult> Edit()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);

            if (employee == null)
            {
                TempData["ErrorMessage"] = "Employee profile not found. Please contact administrator.";
                return RedirectToAction(nameof(Index));
            }

            return View(employee);
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("EmployeeId,Department,Designation")] EmployeeModel employee)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var existingEmployee = await _context.Employees.FirstOrDefaultAsync(e => e.IdentityUserId == userId);

            if (existingEmployee == null)
            {
                TempData["ErrorMessage"] = "Employee profile not found. Please contact administrator.";
                return RedirectToAction(nameof(Index));
            }

            if (employee.EmployeeId != existingEmployee.EmployeeId)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Only update allowed fields: Department and Designation
                    existingEmployee.Department = employee.Department;
                    existingEmployee.Designation = employee.Designation;

                    _context.Update(existingEmployee);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Profile updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.EmployeeId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            return View(existingEmployee);
        }

        private bool EmployeeExists(int id)
        {
            return _context.Employees.Any(e => e.EmployeeId == id);
        }
    }
}

