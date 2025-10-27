using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Reports.RenenueService.Queries;
using GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
using GolfService.Application.Reports.ReportRevenueHlv.Queries;
using GolfService.Share.MessageContract;
using GolfService.Share.MessageContract.Commons;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
using GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Reports.RatioNewRenew.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportProgramPromotion;
using GolfService.Application.Reports.ReportProgramPromotion;
using GolfService.Application.Common.Dtos.Reports.ReportCustomerComeback;
using GolfService.Application.Reports.ReportCustomerComeback.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportAnalyzePeakHourRetail;
using GolfService.Application.Reports.ReportAnalyzePeakHourRetail.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportMeasurComboVsSingleService;
using GolfService.Application.Reports.ReportMeasurComboVsSingleService.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportRetailBehavior;
using GolfService.Application.Reports.ReportRetailBehavior;
using GolfService.Application.Common.Dtos.Reports.ReportNumberProductLastYearThisYear;
using GolfService.Application.Reports.ReportNumberPrdSvcThisYearLastyear.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Common.Dtos.Reports.ReportSegmentMemberByValue;
using GolfService.Application.Reports.ReportSegmentMemberByValue.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
using GolfService.Application.Reports.ReportEfficiencyLessonEachHlv.Queries;
using GolfService.Application.Common.Dtos.Reports.ReportTypeMemberAndSeniorMember;
using GolfService.Application.Reports.ReportTypeMemberAndSeniorMember.Queries;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Kpi.Queries;

namespace GolfService.Application.Common.Configuration.Mappers
{
    public class AutoMappingProfile : Profile
    {
        public AutoMappingProfile()
        {
            /* custom export excel */
            CreateMap<Configs, ConfigMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<GlobalMarkerSample, GlobalMarkerSampleMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* export excel report revenue service */
            CreateMap<CustomReturnDataExcel<List<ReportRevenueServiceResponse>>, ExportExcelReportServiceMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueServiceResponse, ReportRevenueServiceMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ExportExcelReportServiceMessage, ExportExcelRevenueServiceQuery>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report revenue by hlv */
            CreateMap<CustomReturnDataExcel<List<ReportRevenueHlvResponse>>, ReportRevenueHLVByCashFlowMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueHLVByCashFlowMessage, ReportRevenueHlvExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueHlvResponse, ReportRevenueHlvResponseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>, ReportRevenueHLVByCashFlowReverseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueHLVByCashFlowReverseMessage, ReportRevenueHlvReverseExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueHlvReverseResponse, ReportRevenueHlvReverseResponseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            /* report revenue from hlv by revenue training session */
            CreateMap<CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>, ReportRevenueFromHlvBySbddMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueFromHlvBySbddMessage, ReportRevenueHlvExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueFromHvlBySbddDtos, ReportRevenueFromHvlBySbddDtoMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>, ReportRevenueFromHlvBySbddReverseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueFromHlvBySbddReverseMessage, ReportRevenueFromHlvReverseExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRevenueFromHlvBySdddReverseDtos, ReportRevenueFromHlvBySdddReverseDtoMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report service customer odd */
            CreateMap<CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>, ReportSvCustomerOddMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportSvCustomerOddMessage, ReportSvCustomerOddExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportServiceCustomerOddDto, ReportServiceCustomerOddDtoMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>, ReportSvCustomerOddReverseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportSvCustomerOddReverseMessage, ReportSvCustomerOddReverseExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportServiceCustomerOddReverseDto, ReportServiceCustomerOddReverseDtoMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report proportion new renew */
            CreateMap<CustomReturnDataExcel<List<ReportProportionNewRenewDto>>, ReportProportionNewRenewMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportProportionNewRenewMessage, ReportProportionNewRenewExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportProportionNewRenewDto, ReportProportionNewRenewMessageDto>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>, ReportProportionNewRenewReverseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportProportionNewRenewReverseMessage, ReportProportionNRReverseExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportProportionNewRenewReverseDto, ReportProportionNewRenewReverseMessageDto>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report program promotion */
            CreateMap<CustomReturnDataExcel<List<ReportProgramPromotionDtos>>, ReportProgramPromotionMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportProgramPromotionMessage, ReportProgramPromotionExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportProgramPromotionDtos, ReportProgramPromotionMessageDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null)); 

            /* report customer comeback */
            CreateMap<CustomReturnDataExcel<List<ReportCustomerComebackDtos>>, ReportCustomerComebackMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportCustomerComebackMessage, ReportCusComebackExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportCustomerComebackDtos, ReportCustomerComebackMessageDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report anlyze peak hour detail */
            CreateMap<CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>, ReportAnalyzePeakHourRetailMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportAnalyzePeakHourRetailMessage, ReportAnalyzePeakHourRetailExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportAnalyzePeakHourRetailDtos, ReportAnalyzePeakHourRetailMessageDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report measur combo vs single service */
            CreateMap<CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>, ReportMeasurComboVsSingleServiceMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportMeasurComboVsSingleServiceMessage, ReportMeasurComboVsSingleExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportMeasurComboVsSingleServiceDtos, ReportMeasurComboVsSingleServiceMessageDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report retail behavior */
            CreateMap<CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>, ReportRetailBehaviorMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRetailBehaviorMessage, ReportRetailBehaviorQueriesExportExcel>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportRetailBehaviorDtos, ReportRetailBehaviorMessageDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report number prd sv this year last year */
            CreateMap<CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>, ReportNumberPrdSvThisyearLastyearMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportNumberPrdSvThisyearLastyearMessage, ReportNumberPrdSvcThisYearLastYearExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportNumberProductLastYearThisYearMessageDtos, ReportNumberProductLastYearThisYearDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report number member buy course */
            CreateMap<CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>, ReportNumberMemberBuyCourseMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportNumberMemberBuyCourseMessage, ReportNumberMemberBuyCourseExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportNumberMemberBuyCourseMessageDtos, ReportNumberMemberBuyCourseDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            /* report segment member by value */
            CreateMap<CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>, ReportSegmentMemberByValueMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportSegmentMemberByValueMessage, ReportSegmentMemberByValueExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportSegmentMemberByValueMessageDtos, ReportSegmentMemberByValueDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report efficiency lesson each hlv */
            CreateMap<CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>, ReportEfficienLessonEachHlvMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportEfficienLessonEachHlvMessage, ReportEfficiencyLessonEachHlvExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportEfficiencyLessonEachHlvMessageDtos, ReportEfficiencyLessonEachHlvDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* report type member and sernior member */
            CreateMap<CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>, ReportTypeMemberAndSeniorMemberMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportTypeMemberAndSeniorMemberMessage, ReportTypeMemberAndSeniorMemberExportExcelQueries>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<ReportTypeMemberAndSeniorMemberMessageDtos, ReportTypeMemberAndSeniorMemberDtos>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));

            /* KPI report */
            CreateMap<CustomReturnDataExcel<List<KpiReportItemDto>>, KpiReportMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<KpiReportMessage, KpiReportExportExcelQuery>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<KpiReportItemDto, KpiReportItemMessageDto>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<KpiMetricDto, KpiMetricMessageDto>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<Configs, ConfigMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<GlobalMarkerSample, GlobalMarkerSampleMessage>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
        }

    }
}
