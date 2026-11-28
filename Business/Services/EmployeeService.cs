/*Semester Project - Group 12
 * 
 * -----------------Members--------------------------
 * Dichaba Mofokeng, MFKDIC001
 * Simon Baraka, LMDSIM001 
 * Rearabilwe Kgokong, KGKREA001  
 * Khumiso Motata, MTTKAG001 
 */
using Phumla_Kamnandi_GRP_12.Business.Entities;
using Phumla_Kamnandi_GRP_12.Business.Enums;
using Phumla_Kamnandi_GRP_12.Business.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Phumla_Kamnandi_GRP_12.Business.Services
{
    public class EmployeeService : EmployeeServiceInterface
    {
        private readonly EmployeeRepositoryInterface _employeeRepository;
        private const string ADMIN_CODE = "INF2011S"; 
        private const string PasswordHashPrefix = "pbkdf2-sha256";
        private const int PasswordHashIterations = 210000;
        private const int PasswordSaltSize = 16;
        private const int PasswordHashSize = 32;

        public EmployeeService(EmployeeRepositoryInterface employeeRepo)
        {
            _employeeRepository = employeeRepo ?? throw new ArgumentNullException(nameof(employeeRepo));
        }

        /// <summary>
        /// 1. check if email exists
        /// 2. hash password
        /// 3. then creat new employee
        /// 4. save to repo
        /// </summary>
        /// <param name="firstName"></param>
        /// <param name="lastName"></param>
        /// <param name="email"></param>
        /// <param name="phone"></param>
        /// <param name="password"></param>
        /// <param name="role"></param>
        /// <param name="createdByEmployeeId"></param>
        /// <returns></returns>
        public Employee RegisterEmployee(string firstName, string lastName, string email,string phone, string password, EmployeeRole role, string createdByEmployeeId)
        {
            if (string.IsNullOrWhiteSpace(password))
                return null;

            // 1
            if (_employeeRepository.EmailExists(email))
            {
                return null;
            }

            // 2
            string passwordHash = HashPassword(password);

            // 3
            var employee = new Employee(firstName, lastName, email, phone, passwordHash, role, createdByEmployeeId);

            // 4
            _employeeRepository.Add(employee);

            return employee;
        }

        /// <summary>
        /// Employee has to enter the email
        /// and password which will be vefiried
        /// </summary>
        /// <param name="email"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public Employee AuthenticateEmployee(string email, string password)
        {
            var employee = _employeeRepository.GetByEmail(email);

            if (employee == null || !employee.IsActive)
            {
                return null;
            }

            bool needsUpgrade;
            if (VerifyPassword(employee.PasswordHash, password, out needsUpgrade))
            {
                if (needsUpgrade)
                {
                    employee.UpdatePassword(HashPassword(password));
                    _employeeRepository.Update(employee);
                }
                return employee;
            }

            return null;
        }

        public Employee GetEmployeeById(string employeeId)
        {
            return _employeeRepository.GetById(employeeId);
        }

        public Employee GetEmployeeByEmail(string email)
        {
            return _employeeRepository.GetByEmail(email);
        }

        public List<Employee> GetAllEmployees()
        {
            return _employeeRepository.GetAll();
        }

        public bool UpdateEmployeePassword(string employeeId, string oldPassword, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword))
                return false;

            var employee = _employeeRepository.GetById(employeeId);
            if (employee == null)
            {
                return false;
            }

            // Verify old password
            bool needsUpgrade;
            if (!VerifyPassword(employee.PasswordHash, oldPassword, out needsUpgrade))
            {
                return false;
            }

            // Update to new password
            string newPasswordHash = HashPassword(newPassword);
            employee.UpdatePassword(newPasswordHash);
            _employeeRepository.Update(employee);

            return true;
        }


        public bool ValidateAdminCode(string adminCode)
        {
            return adminCode == ADMIN_CODE;
        }
        
        /// <summary>
        /// Only admins can update roles
        /// </summary>
        /// <param name="employeeId"></param>
        /// <param name="newRole"></param>
        /// <param name="updatedByEmployeeId"></param>
        /// <returns></returns>
        public bool UpdateEmployeeRole(string employeeId, EmployeeRole newRole, string updatedByEmployeeId)
        {
            var employee = _employeeRepository.GetById(employeeId);
            var updatedBy = _employeeRepository.GetById(updatedByEmployeeId);

            // Only admins can update roles
            if (employee == null || updatedBy == null || !updatedBy.IsAdmin())
            {
                return false;
            }

            employee.UpdateRole(newRole);
            _employeeRepository.Update(employee);

            return true;
        }

        /// <summary>
        /// Only admins can deactivate employees
        /// </summary>
        /// <param name="employeeId"></param>
        /// <param name="deactivatedByEmployeeId"></param>
        /// <returns></returns>
        public bool DeactivateEmployee(string employeeId, string deactivatedByEmployeeId)
        {
            var employee = _employeeRepository.GetById(employeeId);
            var deactivatedBy = _employeeRepository.GetById(deactivatedByEmployeeId);

            if (employee == null || deactivatedBy == null || !deactivatedBy.IsAdmin())
            {
                return false;
            }

            employee.IsActive = false;
            _employeeRepository.Update(employee);

            return true;
        }

        public bool ActivateEmployee(string employeeId, string activatedByEmployeeId)
        {
            var employee = _employeeRepository.GetById(employeeId);
            var deactivatedBy = _employeeRepository.GetById(activatedByEmployeeId);
            if (employee == null || deactivatedBy == null || !deactivatedBy.IsAdmin())
            {
                return false;
            }

            employee.IsActive = true;
            _employeeRepository.Update(employee);

            return true;

        }

       /// <summary>
       /// Password hashing
       /// </summary>
       /// <param name="password"></param>
       /// <returns></returns>
        private string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password is required", nameof(password));

            byte[] salt = new byte[PasswordSaltSize];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(salt);
            }

            byte[] hash = DerivePasswordHash(password, salt, PasswordHashIterations);
            return string.Join("$", PasswordHashPrefix, PasswordHashIterations.ToString(CultureInfo.InvariantCulture),
                Convert.ToBase64String(salt), Convert.ToBase64String(hash));
        }

        private bool VerifyPassword(string storedHash, string password, out bool needsUpgrade)
        {
            needsUpgrade = false;
            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(password))
                return false;

            if (storedHash.StartsWith(PasswordHashPrefix + "$", StringComparison.Ordinal))
            {
                string[] parts = storedHash.Split('$');
                int iterations;
                if (parts.Length != 4 ||
                    !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out iterations) ||
                    iterations < 10000 || iterations > 1000000)
                    return false;

                try
                {
                    byte[] salt = Convert.FromBase64String(parts[2]);
                    byte[] expectedHash = Convert.FromBase64String(parts[3]);
                    if (salt.Length != PasswordSaltSize || expectedHash.Length != PasswordHashSize)
                        return false;

                    byte[] actualHash = DerivePasswordHash(password, salt, iterations);
                    return FixedTimeEquals(actualHash, expectedHash);
                }
                catch (FormatException)
                {
                    return false;
                }
            }

            // Older accounts use an unsalted SHA-256 digest. Verify it once, then upgrade it at sign-in.
            if (storedHash.Length != 64)
                return false;

            byte[] legacyHash = new byte[PasswordHashSize];
            for (int index = 0; index < legacyHash.Length; index++)
            {
                byte value;
                if (!byte.TryParse(storedHash.Substring(index * 2, 2), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out value))
                    return false;
                legacyHash[index] = value;
            }

            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);
            byte[] calculatedHash;
            using (SHA256 sha256 = SHA256.Create())
                calculatedHash = sha256.ComputeHash(passwordBytes);

            bool verified = FixedTimeEquals(calculatedHash, legacyHash);
            needsUpgrade = verified;
            return verified;
        }

        private static byte[] DerivePasswordHash(string password, byte[] salt, int iterations)
        {
            using (var derivation = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                return derivation.GetBytes(PasswordHashSize);
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;

            int difference = 0;
            for (int index = 0; index < left.Length; index++)
                difference |= left[index] ^ right[index];

            return difference == 0;
        }
    }
}
