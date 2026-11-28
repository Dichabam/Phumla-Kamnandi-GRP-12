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
using System.Linq;

namespace Phumla_Kamnandi_GRP_12.Business.Services
{
    public class ReportingService : ReportingServiceInterface
    {
        private readonly BookingRepositoryInterface _bookingRepository;
        private readonly RoomRepositoryInterface _roomRepository;

        public ReportingService(BookingRepositoryInterface bookingRepo, RoomRepositoryInterface roomRepo)
        {
            _bookingRepository = bookingRepo;
            _roomRepository = roomRepo;
        }
        //Occupancy report generation
        public OccupancyReport GenerateOccupancyReport(DateTime startDate, DateTime endDate)
        {
            var report = new OccupancyReport
            {
                StartDate = startDate,
                EndDate = endDate,
                DailyOccupancies = new List<DailyOccupancy>()
            };

            int totalRooms = _roomRepository.GetAll().Count;

            for (DateTime date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var bookingsForDate = _bookingRepository.GetActiveBookingsForDate(date);
                int occupiedRooms = bookingsForDate.Count;

                var daily = new DailyOccupancy
                {
                    Date = date,
                    TotalRooms = totalRooms,
                    OccupiedRooms = occupiedRooms,
                    AvailableRooms = totalRooms - occupiedRooms,
                    OccupancyPercentage = totalRooms > 0 ? (decimal)occupiedRooms / totalRooms * 100 : 0

                };

                report.DailyOccupancies.Add(daily);
            }

            // Calculate averages
            if (report.DailyOccupancies.Any())
            {
                report.AverageOccupancy = report.DailyOccupancies.Average(d => d.OccupancyPercentage);
                report.TotalRoomNights = report.DailyOccupancies.Sum(d => d.OccupiedRooms);
            }

            return report;
        }

        //Revenue report generation
        public RevenueReport GenerateRevenueReport(DateTime startDate, DateTime endDate)
        {
            var bookings = _bookingRepository.GetByDateRange(startDate, endDate)
                .Where(booking => booking.Status != BookingStatus.Cancelled)
                .ToList();

            var report = new RevenueReport
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalBookings = bookings.Count,
                TotalRevenue = bookings.Sum(b => b.TotalAmount),
                TotalDepositsReceived = bookings
                    .Where(booking => booking.PaymentStatus == PaymentStatus.Paid)
                    .Sum(booking => booking.DepositPaid),
                AverageBookingValue = bookings.Any() ? bookings.Average(b => b.TotalAmount) : 0
            };

            return report;
        }
    }

}
