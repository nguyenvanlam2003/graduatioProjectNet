# Mẫu giải pháp kiến ​​trúc sạch

[!
[! [CodeQl] (https://github.com/jasontaylordev/cleanarchitecture
[!
[!
! [Theo dõi Twitter] (https://img.shields.io/twitter/follow/jasontaylordev?

Mục tiêu của mẫu này là cung cấp một cách tiếp cận đơn giản và hiệu quả để phát triển ứng dụng doanh nghiệp, tận dụng sức mạnh của kiến ​​trúc sạch và ASP.NET Core. Sử dụng mẫu này, bạn có thể dễ dàng tạo một ứng dụng (SPA) một cách dễ dàng với ASP.NET Core và Angular hoặc React, đồng thời tuân thủ các nguyên tắc của kiến ​​trúc sạch. Bắt đầu rất dễ dàng - chỉ cần cài đặt mẫu **. Net ** (xem bên dưới để biết chi tiết đầy đủ).

Nếu bạn thấy dự án này hữu ích, xin vui lòng cho nó một ngôi sao. Cảm ơn! ⭐

## Bắt đầu

Các điều kiện tiên quyết sau đây được yêu cầu xây dựng và chạy giải pháp:

- [.NET 9.0 SDK] (https://dotnet.microsoft.com/doad/dotnet/9.0) (phiên bản mới nhất)
- [Node.js] (https://nodejs.org/) (LTS mới nhất, chỉ yêu cầu nếu bạn đang sử dụng Angular hoặc React)

Cách dễ nhất để bắt đầu là cài đặt [mẫu .NET] (https://www.nuget.org/packages/clean.architecture.solution.template):
`` `
dotnet mới cài đặt Clean.architecture.solution.template
`` `

Sau khi cài đặt, tạo một giải pháp mới bằng cách sử dụng mẫu. Bạn có thể chọn sử dụng Angular, React hoặc tạo một giải pháp chỉ API-Web. Chỉ định khung máy khách bằng tùy chọn `-cf` hoặc`-client-framework` và cung cấp thư mục đầu ra nơi dự án của bạn sẽ được tạo. Dưới đây là một số ví dụ:

Để tạo một ứng dụng một trang (SPA) với Angular và ASP.NET Core:
`` `Bash
dotnet mới ca-sln-client-framework angular-output yourprojectname
`` `

Để tạo một spa với React và ASP.NET Core:
`` `Bash
dotnet mới ca -sln -cf react -o yourprojectname
`` `

Để tạo giải pháp chỉ API-IN API-API-chỉ:
`` `Bash
dotnet mới ca -sln -cf none -o yourprojectname
`` `

Khởi chạy ứng dụng:
`` `Bash
CD SRC/Web
dotnet chạy
`` `

Để tìm hiểu thêm, hãy chạy lệnh sau:
`` `Bash
dotnet mới Ca-SLN--Help
`` `

Bạn có thể tạo các trường hợp sử dụng (lệnh hoặc truy vấn) bằng cách điều hướng đến `./Src/application` và chạy` dotnet mới ca-usecase`. Dưới đây là một số ví dụ:

Để tạo một lệnh mới:
`` `Bash
dotnet mới ca-usecase-tên createdetoDolist-feature-name todolists-lệnh-lệnh-return loại int int int int int int int int int int int int int int int int int
`` `

Để tạo một truy vấn:
`` `Bash
dotnet mới ca -usecase -n gettodos -fn todolists -ut query -rt todosvm
`` `

Để tìm hiểu thêm, hãy chạy lệnh sau:
`` `Bash
dotnet mới Ca-usecase-Help
`` `

## Cơ sở dữ liệu

Mẫu hỗ trợ [postressql] (https://www.postgresql.org), [sqlite] lựa chọn). Chỉ định cơ sở dữ liệu để sử dụng với tùy chọn `--Database`:

`` `Bash
dotnet mới ca-sln-cơ sở dữ liệu [postgresql | sqlite | sqlserver]
`` `

Khi bạn chạy ứng dụng, cơ sở dữ liệu sẽ được tự động tạo (nếu cần) và các lần di chuyển mới nhất sẽ được áp dụng.

Chạy di chuyển cơ sở dữ liệu là dễ dàng. Đảm bảo bạn thêm các cờ sau vào lệnh của mình (giá trị giả sử bạn đang thực thi từ gốc kho)

* `
* `-Startup-Project SRC/Web`
* `-Dữ liệu/Di chuyển-DIR '

Ví dụ: để thêm một di chuyển mới từ thư mục gốc:

 `Di chuyển EF DOTNET Thêm" Samplemigration "-Project SRC \ Cơ sở hạ tầng-Startup-Project SRC \ Web --Output-DIR Dữ liệu \ di chuyển`

## Triển khai

Mẫu này được cấu trúc để theo nhà phát triển Azure CLI (AZD). Bạn có thể tìm hiểu thêm về `azd` trong [tài liệu chính thức] (https://learn.microsoft.com/en-us/azure/developer/azure-developer-cli). Để bắt đầu:

`` `Bash
# Đăng nhập vào Azure
AZD Auth đăng nhập

# Cung cấp và triển khai cho Azure
Azd lên
`` `

## Công nghệ

* [ASP.NET Core 9] (https://docs.microsoft.com/en-us/aspnet/core/introduction-to-aspnet-core)
* [Core Framework Core 9] (https://docs.microsoft.com/en-us/ef/core/)
* [Angular 18] (https://angular.dev/) hoặc [React 18] (https://react.dev/)
* [Mediatr] (https://github.com/jbogard/mediatr)
* [Automapper] (https://automapper.org/)
* [FluentValidation] (https://fluentvalidation.net/)
* [Nunit] (https://nunit.org/), [Fluentasserations] (https://fluentassertions.com/), [MOQ] (https://github.com/devlooped/moq)