global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Booking.Application.Data;
global using Booking.Application.Data.Interceptors;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.EntityFrameworkCore.Diagnostics;

global using System.Reflection;

global using Booking.Domain.ValueObjects;
global using Microsoft.EntityFrameworkCore.Metadata.Builders;
global using Booking.Application.Common;
global using BookingEntity = Booking.Domain.Models.Booking;
global using Booking.Domain.Models;
global using MediatR;
global using Booking.Domain.Abstractions;
global using MassTransit;
global using BuildingBlocks.Messaging.MassTransit;

global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Booking.Domain.Enums;
global using Booking.Application.Bookings.Saga;
global using Booking.Infrastructure.Data.Configurations;
global using MassTransit.EntityFrameworkCoreIntegration;
global using Booking.Infrastructure.BackgroundJobs;