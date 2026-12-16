using CheckChildcareEligibility.Admin.Boundary.Requests;
using CheckChildcareEligibility.Admin.Controllers.Constants;
using CheckChildcareEligibility.Admin.Domain.Constants;
using CheckChildcareEligibility.Admin.Domain.Enums;
using CheckChildcareEligibility.Admin.Gateways.Interfaces;
using CheckChildcareEligibility.Admin.Infrastructure;
using CheckChildcareEligibility.Admin.Models;
using CheckChildcareEligibility.Admin.Usecases;
using CheckChildcareEligibility.Admin.ViewModels;
using static CheckChildcareEligibility.Admin.Models.BulkExportBase;
using CsvHelper;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text;

namespace CheckChildcareEligibility.Admin.Controllers;

public class BulkCheckController : BaseController
{
    private const int TotalErrorsToDisplay = 20;
    private readonly ICheckGateway _checkGateway;
    private readonly IConfiguration _config;

    private readonly IParseBulkCheckFileUseCase _parseBulkCheckFileUseCase;
    private readonly IGetBulkCheckStatusesUseCase _getBulkCheckStatusesUseCase;
    private readonly IDeleteBulkCheckFileUseCase _deleteBulkCheckFileUseCase;
    private readonly ILogger<BulkCheckController> _logger;
    private ILogger<BulkCheckController> _loggerMock;
    private readonly IWebHostEnvironment _environment;

    public BulkCheckController(
        ILogger<BulkCheckController> logger,
        ICheckGateway checkGateway,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IParseBulkCheckFileUseCase parseBulkCheckFileUseCase,
        IGetBulkCheckStatusesUseCase getBulkCheckStatusesUseCase,
        IDeleteBulkCheckFileUseCase deleteBulkCheckFileUseCase,        
        IDfeSignInApiService dfeSignInApiService) : base(dfeSignInApiService, configuration)
    {
        _config = configuration;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _checkGateway = checkGateway ?? throw new ArgumentNullException(nameof(checkGateway));
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _parseBulkCheckFileUseCase = parseBulkCheckFileUseCase;
        _getBulkCheckStatusesUseCase = getBulkCheckStatusesUseCase;
        _deleteBulkCheckFileUseCase = deleteBulkCheckFileUseCase;        
    }

    public IActionResult Bulk_Check()
    {
        string eligibilityType = TempData["eligibilityType"] as string;
        if (eligibilityType == null) { eligibilityType = "Unknown eligibility type"; }
        TempData["eligibilityType"] = eligibilityType;
        var label = EligibilityTypeConstants.Labels.ContainsKey(eligibilityType) ? EligibilityTypeConstants.Labels[eligibilityType] : "Unknown eligibility type";
        TempData["eligibilityTypeLabel"] = label;
        BulkCheckViewModel viewModel = new BulkCheckViewModel();
       
        return View("Bulk_Check", viewModel);
    }

    [HttpGet]
    public IActionResult DownloadTemplate(string eligibilityType)
    {
        string fileName =  eligibilityType switch
        {
          "WF" => "WFBulkCheckTemplate.csv",
          "EYPP" => "EYPPBulkCheckTemplate.csv",
            _ => "BulkCheckTemplate.csv"
    };                   
        var path = Path.Combine(_environment.WebRootPath, "documents", fileName);

        Response.Headers.CacheControl = "no-store, no-cache, must-revalidate, max-age=0";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.Expires = "0";

        return PhysicalFile(path, "text/csv", fileName);
    }

    [HttpPost]
    public async Task<IActionResult> Bulk_Check(IFormFile fileUpload, string eligibilityType)
    {
        BulkCheckViewModel viewModel = new BulkCheckViewModel();
        var establishmentNumber = _Claims.Organisation.EstablishmentNumber;
        TempData["eligibilityType"] = eligibilityType;

        // Validation for file upload
        if (fileUpload == null)
        {
            TempData["ErrorMessage"] = BulkCheckControllerValidationMessages.NoFileSelected;

            return RedirectToAction("Bulk_Check", viewModel);
        }
        else if (fileUpload.Length >= 10 * 1024 * 1024) // 10 MB limit
        {
            TempData["ErrorMessage"] = BulkCheckControllerValidationMessages.FileTooLarge;
            return RedirectToAction("Bulk_Check", viewModel);
        }
        else if (fileUpload.ContentType.ToLower() != "text/csv") {

            TempData["ErrorMessage"] = BulkCheckControllerValidationMessages.IncorrectFileType;

            return RedirectToAction("Bulk_Check", viewModel);
        }
      
        var fileName = fileUpload.FileName;
        var submittedBy = $"{_Claims?.User.FirstName} {_Claims?.User.Surname}";
        var timeNow = DateTime.UtcNow;

        // Rate limiting - only successful uploads count towards the limit; failed/errored
        // uploads (validation issues, parse errors, submission failures) are not counted.
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString("FirstSubmissionTimeStamp")))
        {
            var firstSubmissionTimeStampString = HttpContext.Session.GetString("FirstSubmissionTimeStamp");
            DateTime.TryParse(firstSubmissionTimeStampString, out var firstSubmissionTimeStamp);
            var timein1Hour = firstSubmissionTimeStamp.AddHours(1);

            if (timeNow >= timein1Hour)
            {
                HttpContext.Session.Remove("BulkSubmissions");
                HttpContext.Session.Remove("FirstSubmissionTimeStamp");
            }
        }

        TempData["Response"] = "data_issue";

        var requestItems = new List<IEligibilityServiceType>();

        var sessionCount = HttpContext.Session.GetInt32("BulkSubmissions") ?? 0;

        if (sessionCount >= int.Parse(_config["BulkUploadAttemptLimit"]))
        {
            TempData["ErrorMessage"] = BulkCheckControllerValidationMessages.BulkUploadAttemptLimitReached(_config["BulkUploadAttemptLimit"]);
            return RedirectToAction("Bulk_Check", viewModel);
        }

        var errorsViewModel = new BulkCheckErrorsViewModel();

        try
        {
          //  var checkRowLimit = int.Parse(_config["BulkEligibilityCheckLimit"]);

            using (var fileStream = fileUpload.OpenReadStream())
            {
              
                var parsedItems = await _parseBulkCheckFileUseCase.Execute(fileStream,
                    eligibilityType == "EYPP" ?
                    Domain.Enums.CheckEligibilityType.EarlyYearPupilPremium :
                    eligibilityType == "2YO" ? Domain.Enums.CheckEligibilityType.TwoYearOffer :
                    eligibilityType == "WF" ? Domain.Enums.CheckEligibilityType.WorkingFamilies :
                    Domain.Enums.CheckEligibilityType.None);

                if (parsedItems.ValidRequests == null || !parsedItems.ValidRequests.Any())
                {
                    if (!parsedItems.Errors.Any() && string.IsNullOrWhiteSpace(parsedItems.ErrorMessage))
                    {

                        TempData["ErrorMessage"] = BulkCheckControllerValidationMessages.EmptyFile;
                        errorsViewModel.Errors = new List<CheckRowError>();
                        
                        return RedirectToAction("Bulk_Check", viewModel);
                    }
                }

                // Display error message if returned from use case.
                if (!string.IsNullOrWhiteSpace(parsedItems.ErrorMessage))
                {
                    TempData["ErrorMessage"] = parsedItems.ErrorMessage;
                    return RedirectToAction("Bulk_Check", viewModel);
                }

                if (parsedItems.Errors.Any())
                {
                    errorsViewModel.TotalErrorCount = parsedItems.Errors.Count();

                    var csvRowErrors = parsedItems.Errors.Take(TotalErrorsToDisplay);

                    errorsViewModel.Errors = parsedItems.Errors
                        .Select(error =>
                            new CheckRowError() { LineNumber = error.LineNumber, Message = error.Message });

                    return View("BulkOutcome/Error_Data_Issue", errorsViewModel);
                }

                requestItems.AddRange(parsedItems.ValidRequests);
            }

        }
        catch (Exception ex)
        {
            _logger.LogError("ImportEstablishmentData", ex);

            errorsViewModel.ErrorMessage = ex.Message;
            return View("BulkOutcome/Error_Data_Issue", errorsViewModel);
        }

        var result = await _checkGateway.PostBulkCheck(new CheckEligibilityRequestBulk { Meta = new(){Filename = fileName, SubmittedBy = submittedBy}, Data = requestItems });

        if (string.IsNullOrWhiteSpace(result?.Links?.Get_Progress_Check))
        {
            TempData["ErrorMessage"] = BulkCheckControllerValidationMessages.BulkSubmissionFailed;
            return RedirectToAction("Bulk_Check", viewModel);
        }

        RecordSuccessfulBulkUploadAttempt();

        HttpContext.Session.SetString("Get_Progress_Check", result.Links.Get_Progress_Check);
        HttpContext.Session.SetString("Get_BulkCheck_Results", result.Links.Get_BulkCheck_Results);
        TempData["JustUploaded"] = "true";
        return RedirectToAction("Bulk_Check_Status");
    }

    private void RecordSuccessfulBulkUploadAttempt()
    {
        var newCount = (HttpContext.Session.GetInt32("BulkSubmissions") ?? 0) + 1;
        HttpContext.Session.SetInt32("BulkSubmissions", newCount);

        if (newCount == 1)
        {
            HttpContext.Session.SetString("FirstSubmissionTimeStamp", DateTime.UtcNow.ToString());
        }
    }

    public async Task<IActionResult> Bulk_Loader()
    {
        var result = await _checkGateway.GetBulkCheckProgress(HttpContext.Session.GetString("Get_Progress_Check"));
        if (result != null)
        {
            TempData["totalCounter"] = result.Data.Total;
            TempData["currentCounter"] = result.Data.Complete;


            if (result.Data.Complete >= result.Data.Total) return RedirectToAction("Bulk_check_success");
        }

        return View();
    }

    public async Task<IActionResult> Bulk_check_success()
    {
        string eligibilityType = TempData["eligibilityType"] as string;
        if (eligibilityType == null) { eligibilityType = "Unknown eligibility type"; }
        TempData["eligibilityType"] = eligibilityType;
        var label = EligibilityTypeConstants.Labels.ContainsKey(eligibilityType) ? EligibilityTypeConstants.Labels[eligibilityType] : "Unknown eligibility type";
        TempData["eligibilityTypeLabel"] = label;
        TempData["filePrefix"] = GetFileNamePrefix(eligibilityType);

        return View("BulkOutcome/Success");
    }

    public async Task<IActionResult> Bulk_check_download()
    {
        string eligibilityType = TempData["eligibilityType"] as string;
        if (eligibilityType == null) { eligibilityType = "Unknown eligibility type"; }
        var filePrefix = GetFileNamePrefix(eligibilityType);
        TempData["filePrefix"] = filePrefix;
        Enum.TryParse(eligibilityType, out CheckEligibilityType eligibilityTypeEnum);
        var exportData = await _checkGateway.LoadBulkCheckResults(HttpContext.Session.GetString("Get_BulkCheck_Results"), eligibilityTypeEnum);

        var fileName = $"{filePrefix}-outcomes-{DateTime.Now.ToString("yyyyMMdd")}.csv";

        var result = WriteCsvToMemory(exportData, eligibilityTypeEnum);
        var memoryStream = new MemoryStream(result);
        return new FileStreamResult(memoryStream, "text/csv") { FileDownloadName = fileName };
    }

    public async Task<IActionResult> Bulk_check_file_download(string bulkCheckId, string eligibilityType = "")
    {
        if (string.IsNullOrWhiteSpace(eligibilityType))
            eligibilityType = TempData["eligibilityType"]?.ToString();

        var filePrefix = GetFileNamePrefix(eligibilityType);
        TempData["filePrefix"] = filePrefix;
        Enum.TryParse(eligibilityType, out CheckEligibilityType eligibilityTypeEnum);
        var exportData = await _checkGateway.LoadBulkCheckResults(bulkCheckId, eligibilityTypeEnum);
        var outputfileName = $"{filePrefix}-outcomes-{DateTime.Now.ToString("yyyyMMdd")}.csv";

        var result = WriteCsvToMemory(exportData, eligibilityTypeEnum);
        var memoryStream = new MemoryStream(result);
        return new FileStreamResult(memoryStream, "text/csv") { FileDownloadName = outputfileName };
    }

    [HttpGet]
    public async Task<IActionResult> Bulk_check_file_delete(string bulkCheckId)
    {
        var response = await _getBulkCheckStatusesUseCase.Execute(
            _Claims.Organisation.EstablishmentNumber,
            HttpContext.Session);

        var batchFile = response.FirstOrDefault(x => x.BulkCheckId == bulkCheckId);

        if (batchFile == null)
        {
            return RedirectToAction("Bulk_Check_Status");
        }

        ViewBag.BulkCheckId = batchFile.BulkCheckId;
        ViewBag.Filename = batchFile.Filename;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Bulk_check_file_delete_confirmed(string bulkCheckId)
    {
        await _deleteBulkCheckFileUseCase.Execute(bulkCheckId, HttpContext.Session);

        TempData["FileDeleted"] = "true";

        return RedirectToAction("Bulk_Check_Status");
    }

    private byte[] WriteCsvToMemory(IEnumerable<IBulkExport> records, CheckEligibilityType checkEligibilityType)
    {

        using (var memoryStream = new MemoryStream())
        using (var streamWriter = new StreamWriter(
            memoryStream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
        using (var csvWriter = new CsvWriter(streamWriter, CultureInfo.InvariantCulture))
        {
            var rows = records.ToList();
            var includeErrorColumns = rows.Any(row => row.Outcome == IBulkExport.SystemErrorOutcome);

            switch (checkEligibilityType)
            {
                case CheckEligibilityType.WorkingFamilies:
                    WriteBulkExportRecords(csvWriter, rows.Cast<BulkExportWorkingFamilies>(), includeErrorColumns);
                    break;
                case CheckEligibilityType.EarlyYearPupilPremium:
                    WriteBulkExportRecords(csvWriter, rows.Cast<BulkExportEYPP>(), includeErrorColumns);
                    break;
                default:
                    WriteBulkExportRecords(csvWriter, rows.Cast<BulkExport2YO>(), includeErrorColumns);
                    break;
            }
            streamWriter.Flush();
            return memoryStream.ToArray();
        }
    }
    private static void WriteBulkExportRecords<T>(CsvWriter csv, IEnumerable<T> rows, bool includeErrorColumns)
        where T : IBulkExport
    {
        var map = csv.Context.AutoMap<T>();
        var nextIndex = map.GetMaxIndex() + 1;
        var type = typeof(T);
        map.Map(type, type.GetProperty(nameof(IBulkExport.ErrorCode))!)
            .Ignore(!includeErrorColumns).Index(nextIndex).Name("Error code");
        map.Map(type, type.GetProperty(nameof(IBulkExport.CorrelationId))!)
            .Ignore(!includeErrorColumns).Index(nextIndex + 1).Name("Correlation ID");
        csv.Context.RegisterClassMap(map);
        csv.WriteRecords(rows);
    }

    private string GetFileNamePrefix(string? eligibilityType)
    {
        switch (eligibilityType)
        {
            case "2YO":
            case "TwoYearOffer":
                return "two-year-offer";
            case "EYPP":
            case "EarlyYearPupilPremium":
                return "early-year-pupil-premium";
            default:
                return "working-families";
        }
    }

    public async Task<IActionResult> Bulk_Check_Status(int pageNumber = 1)
    {
        var response = (await _getBulkCheckStatusesUseCase.Execute(_Claims.Organisation.EstablishmentNumber, HttpContext.Session)).Where(x => x.Status != "Deleted");
        var totalRecords = response.Count();
        var pageSize = 10;
        var checks = response
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new BulkCheckStatusViewModel
            {
                DateSubmitted = x.SubmittedDate, 
                EligibilityType = x.EligibilityType,
                Filename = x.Filename,
                BulkCheckId = x.BulkCheckId,
                Status = x.Status,
                SubmittedBy = x.SubmittedBy
            })
            .OrderByDescending(x=> x.DateSubmitted);

        ViewBag.CurrentPage = pageNumber;
        ViewBag.TotalRecords = totalRecords;
        ViewBag.TotalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
        ViewBag.RecordsPerPage = pageSize;

        var vm = new BulkCheckStatusesViewModel()
        {
            Checks = checks.ToList()
        };

        return View(vm);
    }

    public IActionResult Bulk_Check_Explainer()
    {
        return View("Bulk_Check_Explainer");
    }
}