global using Seating.API.Models;
global using StackExchange.Redis;
global using System.Net;
global using System.Text.Json;
global using System.Text.Json.Serialization;

global using BuildingBlocks.CQRS;
global using Marten;
global using Seating.API.Services;

global using Carter;
global using Mapster;
global using MediatR;

global using BuildingBlocks.Exceptions;
global using Seating.API.Exceptions;
global using Microsoft.AspNetCore.Mvc;
global using BuildingBlocks.Behaviors;

global using BuildingBlocks.Exceptions.Handler;
global using FluentValidation;

global using HealthChecks.UI.Client;
global using Microsoft.AspNetCore.Diagnostics.HealthChecks;

global using BuildingBlocks.Messaging.Events;
global using Pricing.Grpc;
global using Google.Protobuf.WellKnownTypes;
global using Grpc.Core;
global using Polly.CircuitBreaker;
global using Polly.Timeout;

global using MassTransit;

global using BuildingBlocks.Messaging.MassTransit;
global using Microsoft.Extensions.Caching.StackExchangeRedis;
global using Microsoft.Extensions.Http.Resilience;
global using Polly;

global using System.Diagnostics;
global using BuildingBlocks.Security;

global using Microsoft.AspNetCore.SignalR;
global using Seating.API.Hubs;