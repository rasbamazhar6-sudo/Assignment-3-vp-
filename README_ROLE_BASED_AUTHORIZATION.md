# Role-Based Authorization System Documentation

## Overview
This ASP.NET Core MVC application implements a complete role-based authorization system using ASP.NET Core Identity. The system supports two roles: **Admin** and **Employee**.

## Features Implemented

### 1. Role Creation on Startup
- **Location**: `Program.cs` and `Services/RoleInitializationService.cs`
- **Functionality**: 
  - Automatically creates "Admin" and "Employee" roles on application startup if they don't exist
  - Uses `RoleManager<IdentityRole>` to manage roles
  - Logs all role creation activities

### 2. Role Assignment During Registration
- **Location**: `Areas/Identity/Pages/Account/Register.cshtml.cs`
- **Logic**:
  - **First user** → Automatically assigned **Admin** role
  - **Subsequent users** → Automatically assigned **Employee** role
  - Roles are assigned immediately after user creation
  - User is signed out and signed in again to refresh claims (including roles)

### 3. Default Admin User
- **Location**: `Services/RoleInitializationService.cs`
- **Functionality**:
  - Creates a default admin user if no admin users exist
  - Default credentials (configurable in `appsettings.json`):
    - Email: `admin@leavemanagement.com`
    - Password: `Admin@123`
  - Can be customized via configuration:
    ```json
    "AdminSettings": {
      "Email": "your-admin@email.com",
      "Password": "YourSecurePassword123"
    }
    ```

### 4. Controller Authorization
All controllers are protected with appropriate authorization attributes:

#### Admin-Only Controllers
- `EmployeesController` - `[Authorize(Roles = "Admin")]`
- `AdminController` - `[Authorize(Roles = "Admin")]`

#### Employee-Only Controllers
- `ProfileController` - `[Authorize(Roles = "Employee")]`

#### Role-Based Actions
- `LeaveController` - `[Authorize]` (both roles can access, with different permissions)
  - Admin: Can view/edit all leaves
  - Employee: Can only view/edit their own leaves

### 5. Dynamic Navigation Menu
- **Location**: `Views/Shared/_Layout.cshtml`
- **Implementation**: Uses `User.IsInRole("Admin")` and `User.IsInRole("Employee")` to show/hide menu items

#### Admin Menu Items:
- Employees
- Leave Requests
- Manage Roles

#### Employee Menu Items:
- My Profile
- Apply Leave
- My Leaves

### 6. Access Denied Handling
- **Location**: `Controllers/ErrorController.cs` and `Views/Error/AccessDenied.cshtml`
- **Functionality**: 
  - Custom access denied page for unauthorized access attempts
  - Configured in `Program.cs` using `UseStatusCodePagesWithReExecute`

## Code Structure

### Key Files

1. **Program.cs**
   - Configures Identity with roles
   - Initializes roles and default admin on startup
   - Sets up authorization middleware

2. **Services/RoleInitializationService.cs**
   - Reusable service for role initialization
   - Handles role creation and default admin setup
   - Well-documented with XML comments

3. **Areas/Identity/Pages/Account/Register.cshtml.cs**
   - Handles user registration
   - Assigns roles based on user count (first = Admin, others = Employee)

4. **Controllers/AdminController.cs**
   - Admin-only controller for managing user roles
   - Actions: `Users()`, `AssignRole()`, `RemoveRole()`

5. **Views/Shared/_Layout.cshtml**
   - Dynamic navigation menu based on user roles
   - Uses `User.IsInRole()` checks

## Usage Examples

### Assigning Roles Programmatically

```csharp
// In a controller or service
var userManager = HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
var roleManager = HttpContext.RequestServices.GetRequiredService<RoleManager<IdentityRole>>();

// Check if role exists
if (!await roleManager.RoleExistsAsync("Admin"))
{
    await roleManager.CreateAsync(new IdentityRole("Admin"));
}

// Assign role to user
var user = await userManager.FindByEmailAsync("user@example.com");
await userManager.AddToRoleAsync(user, "Admin");

// Check if user is in role
bool isAdmin = await userManager.IsInRoleAsync(user, "Admin");

// Get all roles for a user
var roles = await userManager.GetRolesAsync(user);
```

### Checking Roles in Views

```razor
@if (User.IsInRole("Admin"))
{
    <p>Admin content</p>
}

@if (User.IsInRole("Employee"))
{
    <p>Employee content</p>
}
```

### Checking Roles in Controllers

```csharp
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    // All actions require Admin role
}

[Authorize] // Requires authentication
public class LeaveController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("Admin"))
        {
            // Admin logic
        }
        else if (User.IsInRole("Employee"))
        {
            // Employee logic
        }
    }
}
```

## Security Best Practices

1. **Always use `[Authorize]` attributes** on controllers/actions that require authentication
2. **Use role-specific authorization** (`[Authorize(Roles = "Admin")]`) for role-based access
3. **Never trust client-side checks alone** - always verify on the server
4. **Log role assignments** for audit purposes
5. **Use strong passwords** for default admin account
6. **Change default admin credentials** after first deployment

## Testing the System

### Test Scenario 1: First User Registration
1. Register a new user
2. User should automatically get **Admin** role
3. Login → Should see Admin menu items

### Test Scenario 2: Subsequent User Registration
1. Register another user
2. User should automatically get **Employee** role
3. Login → Should see Employee menu items

### Test Scenario 3: Role Assignment via Admin Panel
1. Login as Admin
2. Navigate to "Manage Roles"
3. Assign "Admin" role to an Employee user
4. That user logs out and logs back in
5. Should now see Admin menu items

### Test Scenario 4: Unauthorized Access
1. Login as Employee
2. Try to access `/Employees` (Admin-only)
3. Should be redirected to Access Denied page

## Troubleshooting

### Issue: Roles not showing in navigation menu
**Solution**: User must log out and log back in after role assignment to refresh claims.

### Issue: First user not getting Admin role
**Solution**: Check logs for role assignment errors. Ensure `RoleManager` is properly injected.

### Issue: Access Denied even with correct role
**Solution**: 
- Verify user is actually in the role: `await userManager.IsInRoleAsync(user, "Admin")`
- Check that user has logged out and logged back in after role assignment
- Verify `[Authorize(Roles = "Admin")]` attribute is correctly applied

## Configuration

### appsettings.json
```json
{
  "AdminSettings": {
    "Email": "admin@leavemanagement.com",
    "Password": "Admin@123"
  }
}
```

## Notes

- **Claims Refresh**: After role assignment, users must log out and log back in for changes to take effect in the UI (claims are cached during the session)
- **Single Role Policy**: The system ensures users have only one role (Admin or Employee) at a time
- **Audit Logging**: All role operations are logged for security auditing

