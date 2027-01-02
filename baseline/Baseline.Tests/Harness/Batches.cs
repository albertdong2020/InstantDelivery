namespace Baseline.Tests.Harness;

/// <summary>
/// Which migration batch each test belongs to (docs/迁移批次.md). With
/// BASELINE_BATCH=4, the cases of batches 5-8 are skipped: their endpoints do
/// not exist yet. Without it, everything runs, as in lesson 1.
///
/// The numbers of cases per batch are checked by verify.sh: a test that is
/// silently skipped must not look like a test that passed.
/// </summary>
public static class Batches
{
    private static readonly Dictionary<int, string[]> Tests = new()
    {
        [3] =
        [
            "Each_seed_account_logs_in_and_gets_its_roles", "Wrong_password_is_rejected",
            "Change_password_then_only_the_new_one_works", "Change_password_is_rejected",
            "KnownBug_wrong_current_password_is_a_server_error", "Package_cost_is_public",
        ],
        [4] =
        [
            "Vehicle_by_id", "Vehicles_page", "Vehicle_models_list",
            "Logged_courier_data", "Employee_by_id", "Employees_page", "Employees_page_sorted_and_filtered",
            "Employees_with_packages_page", "Employees_with_vehicles_page",
            "KnownBug_customer_can_page_through_all_employees", "KnownBug_customer_can_read_employee_salary",
        ],
        [5] =
        [
            "Package_by_id", "Package_history_is_public", "Employee_of_a_package", "Packages_page",
            "Packages_page_of_logged_courier", "KnownBug_wpf_filter_for_new_packages_does_not_match_the_api",
            "KnownBug_customer_can_read_all_packages",
            "Company_statistics", "KnownBug_customer_can_read_company_statistics",
            "Address_of_logged_in_customer", "Profile_of_logged_in_customer", "Profile_is_refused_for_non_customers",
            "Package_statistics_without_packages", "Packages_page_without_packages",
            "Users_page", "Users_page_is_refused_for_non_admins",
        ],
        [6] =
        [
            "Available_vehicles_leave_out_the_assigned_one", "Add_vehicle_then_it_can_be_read",
            "Add_vehicle_without_registration_number_is_rejected", "Update_vehicle_then_it_is_changed",
            "Update_unknown_vehicle_is_not_found", "Delete_vehicle_then_it_is_gone_and_its_driver_has_none",
            "Delete_unknown_vehicle_is_not_found", "Add_vehicle_model_then_it_is_listed",
            "Add_vehicle_model_with_fractional_payload_is_rejected",
            "Change_vehicle_then_take_it_away", "Change_vehicle_of_unknown_employee_is_not_found",
            "KnownBug_unknown_vehicle_takes_the_current_one_away",
            "Add_employee_then_it_is_listed_with_role_and_user_name", "Add_employee_with_lower_case_name_is_rejected",
            "Update_employee_then_it_is_changed_except_the_role", "KnownBug_update_employee_saves_an_invalid_name",
            "Update_unknown_employee_is_not_found", "Delete_employee_then_packages_go_back_to_the_warehouse",
            "KnownBug_deleted_courier_can_log_in_and_see_all_packages", "Delete_unknown_employee_is_not_found",
            "KnownBug_customer_can_delete_an_employee",
        ],
        [7] =
        [
            "Employees_available_for_a_package", "KnownBug_employee_without_packages_is_not_available",
            "Register_package_then_it_can_be_read", "Register_too_heavy_package_is_rejected",
            "Assign_package_then_the_employee_has_it", "KnownBug_assign_with_unknown_id_is_a_server_error",
            "KnownBug_customer_can_assign_a_package",
            "Deliver_package_then_the_courier_no_longer_has_it", "Deliver_package_without_courier_is_rejected",
            "Leave_a_notice_then_the_courier_no_longer_has_the_package", "Delete_package_then_it_is_gone",
            "Writes_to_unknown_packages_are_not_found", "General_statistics_after_changes",
        ],
        [8] =
        [
            "Register_then_new_customer_can_log_in_and_read_profile", "Register_with_different_passwords_is_rejected",
            "Register_with_taken_user_name_is_rejected", "KnownBug_register_hides_why_the_user_name_is_refused",
            "Send_packages_then_they_are_listed_newest_first", "Send_package_with_zero_weight_is_rejected",
            "Package_statistics_after_sending_packages", "Update_profile_then_it_is_changed",
            "Update_profile_without_last_name_is_rejected",
            "Change_role_then_new_login_has_it", "Change_role_of_unknown_user_is_not_found",
            "Change_role_is_refused_for_non_admins",
        ],
    };

    // Anonymous_is_refused has one row per endpoint, and the endpoints are spread over all batches.
    private static readonly Dictionary<int, string[]> AnonymousRows = new()
    {
        [3] = ["GET Account/Roles", "POST Account/ChangePassword"],
        [4] =
        [
            "GET Vehicles/999999", "GET Vehicles/Page", "GET Vehicles/Models",
            "GET Employees/LoggedCourierData", "GET Employees/999999", "GET Employees/Page",
            "GET Employees/Packages/Page", "GET Employees/Vehicles/Page",
        ],
        [5] =
        [
            "GET Packages/999999", "GET Packages/Employee/Page", "GET Packages/LoggedEmployee/Page",
            "GET Packages/999999/Employee", "GET Statistics/Finance", "GET Statistics/General",
            "GET Customers/Packages/Page", "GET Customers/Address", "GET Customers/Profile",
            "GET Customers/Packages/Statistics", "GET Users/Page",
        ],
        [6] =
        [
            "GET Vehicles/Available/Page", "POST Vehicles", "PUT Vehicles", "DELETE Vehicles/999999",
            "POST Vehicles/Models", "POST Employees", "PUT Employees", "DELETE Employees/999999",
            "POST Employees/ChangeVehicle",
        ],
        [7] =
        [
            "POST Packages/Register", "POST Packages/MarkAsDelivered", "POST Packages/Assign/999999",
            "GET Packages/AvailableEmployees/Page", "DELETE Packages/999999", "POST Packages/DetachPackageFromEmployee",
        ],
        [8] = ["POST Customers/SendPackage", "POST Customers/UpdateProfile", "POST Users/ChangeRole/nobody"],
    };

    // Cases that recorded a bug, by the batch that fixes it. They stay, and still pass,
    // against the old API. What is right instead is tested in PermissionTests (16a),
    // DataLogicTests (16b), ErrorAnswerTests (16c) and MailTests (16d).
    // "Method(Customer)" is one row of a theory: the one whose first argument is that.
    private static readonly Dictionary<string, string[]> Replaced = new()
    {
        ["16a"] =
        [
            "KnownBug_customer_can_read_employee_salary", "KnownBug_customer_can_page_through_all_employees",
            "KnownBug_customer_can_read_all_packages", "KnownBug_customer_can_read_company_statistics",
            "KnownBug_customer_can_delete_an_employee", "KnownBug_customer_can_assign_a_package",
            "KnownBug_deleted_courier_can_log_in_and_see_all_packages", "Logged_courier_data(Customer)",
        ],
        ["16b"] =
        [
            "KnownBug_employee_without_packages_is_not_available", "KnownBug_assign_with_unknown_id_is_a_server_error",
            "KnownBug_unknown_vehicle_takes_the_current_one_away",
        ],
        ["16c"] =
        [
            "KnownBug_wrong_current_password_is_a_server_error", "KnownBug_update_employee_saves_an_invalid_name",
            "KnownBug_register_hides_why_the_user_name_is_refused",
        ],
        ["16d"] = ["Add_employee_then_it_is_listed_with_role_and_user_name"], // sends no e-mail address
    };

    /// <summary>Called before every case (ApiTest). An unknown test fails instead of being skipped.</summary>
    public static void SkipIfLater()
    {
        var test = (Xunit.v3.IXunitTest)TestContext.Current.Test!;
        var method = test.TestMethod.MethodName;
        var batch = method == "Anonymous_is_refused"
            ? Find(AnonymousRows, $"{test.TestMethodArguments[0]} {((string)test.TestMethodArguments[1]!).Split('?')[0]}")
            : Find(Tests, method);

        if (Settings.Batch > 0 && batch > Settings.Batch)
            Assert.Skip($"batch {batch}");
        var row = $"{method}({test.TestMethodArguments.FirstOrDefault()})";
        foreach (var fix in Settings.Fixed)
            if (Replaced[fix].Contains(method) || Replaced[fix].Contains(row)) // an unknown batch throws
                Assert.Skip($"fixed in batch {fix}");
        if (Settings.RunLog.Length > 0)
            File.AppendAllText(Settings.RunLog, $"{batch} {test.UniqueID}\n");
    }

    private static int Find(Dictionary<int, string[]> map, string name) =>
        map.Where(p => p.Value.Contains(name)).Select(p => p.Key).SingleOrDefault() is var b and > 0
            ? b
            : throw new InvalidOperationException($"{name} is not in Batches.cs: which migration batch does it belong to?");
}
