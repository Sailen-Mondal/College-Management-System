// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Worker service host bootstrapping DI, Communication channel dispatchers, and OutboxDrainWorker.

using CMS.Business.Common;
using CMS.Business.Communication;
using CMS.DataAccess.Core;
using CMS.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection(OutboxOptions.SectionName));
builder.Services.AddCmsDataAccess(builder.Configuration);
builder.Services.AddCmsBusinessCore();
builder.Services.AddCommunicationCoreServices(builder.Configuration);
builder.Services.AddHostedService<OutboxDrainWorker>();

var host = builder.Build();
host.Run();
