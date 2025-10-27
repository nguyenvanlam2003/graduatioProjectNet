# CleanArchologist

Dự án được tạo bằng cách sử dụng phiên bản [Clean.architecture.solution.template] (CarePositoryUrl) Phiên bản.

## Xây dựng

Chạy `DotNet Build -tl` để xây dựng giải pháp.

## Chạy

Để chạy ứng dụng web:

`` `Bash
CD. \ SRC \ Web \
dotnet đồng hồ chạy
`` `

Điều hướng đến https: // localhost: 5001. Ứng dụng sẽ tự động tải lại nếu bạn thay đổi bất kỳ tệp nguồn nào.

## Kiểu và định dạng mã

Mẫu bao gồm [EditorConfig] (https://editorconfig.org/) để giúp duy trì các kiểu mã hóa nhất quán cho nhiều nhà phát triển làm việc trên cùng một dự án trên các trình soạn thảo và IDE khác nhau. Tệp **. EditorConfig ** xác định các kiểu mã hóa áp dụng cho giải pháp này.

## Mã giàn giáo

Mẫu bao gồm hỗ trợ cho các lệnh và truy vấn mới của giàn giáo.

Bắt đầu trong thư mục `. \ Src \ Ứng dụng \`.

Tạo một lệnh mới:

`` `
dotnet mới ca-usecase-tên createdetoDolist-feature-name todolists-lệnh-lệnh-return loại int int int int int int int int int int int int int int int int int
`` `

Tạo một truy vấn mới:

`` `
dotnet mới ca -usecase -n gettodos -fn todolists -ut query -rt todosvm
`` `

Nếu bạn gặp phải lỗi *"Không có mẫu hoặc tiểu ban nào được tìm thấy khớp: 'Ca-usecase'." *, Cài đặt mẫu và thử lại:

`` `Bash
dotnet mới Cài đặt Clean.Architecture.Solution.Template :: CapackageVersion
`` `

## Giúp đỡ
Để tìm hiểu thêm về mẫu, hãy truy cập [Trang web dự án] (CarePositoryUrl). Tại đây bạn có thể tìm thấy hướng dẫn bổ sung, yêu cầu các tính năng mới, báo cáo lỗi và thảo luận về mẫu với người dùng khác.