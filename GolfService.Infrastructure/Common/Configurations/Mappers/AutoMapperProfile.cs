
using AutoMapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Domain.Entities.ProductEntity;

namespace GolfService.Infrastructure.Common.Configurations.Mappers
{
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile() {
            CreateMap<BookingScheduleDto, VisualDayScheduleDetailDto>()
                .ForMember(dest => dest.line_id, opt => opt.Ignore()); ;
        }
    }
}
