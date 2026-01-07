using AutoMapper;
using GolfService.Share.MessageContract;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;

namespace GolfService.Application.Common.Configuration.Mappers
{
    public class AutoMappingProfile : Profile
    {
        public AutoMappingProfile()
        {
         
            
            /* KPI report */
             CreateMap<KpiReportItemDto, KpiReportItemMessageDto>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
            CreateMap<KpiMetricDto, KpiMetricMessageDto>().ReverseMap().ForAllMembers(x => x.Condition((src, dest, srcMember) => srcMember != null));
        }

    }
}
