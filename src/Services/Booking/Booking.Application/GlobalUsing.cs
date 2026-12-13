global using Booking.Domain.Abstractions;
global using MediatR;
global using Booking.Domain.Models;
global using Microsoft.EntityFrameworkCore;
global using BookingEntity = Booking.Domain.Models.Booking;
global using BuildingBlocks.Messaging.Events;
global using BuildingBlocks.CQRS;
global using FluentValidation;
global using Booking.Domain.ValueObjects;
global using Booking.Application.Data;
global using Booking.Domain.Enums;
global using Microsoft.Extensions.Logging;
global using Booking.Application.Exceptions;
global using Booking.Domain.Services;
global using Booking.Application.Dtos;
global using Booking.Application.Bookings.Commands.CreateBooking;
global using MassTransit;

global using Booking.Application.Common;
global using Booking.Domain.Events;

global using BuildingBlocks.Behaviors;
global using BuildingBlocks.Messaging.MassTransit;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using System.Reflection;