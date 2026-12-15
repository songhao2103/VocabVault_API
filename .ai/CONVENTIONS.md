# Quy ??c code

## Naming

- Class, method và property dùng PascalCase.
- Private field dùng `_camelCase`.
- Handler có h?u t? `Handler`, validator có h?u t? `Validator`, repository có h?u t? `Repository`.
- EF configuration hi?n t?i dùng h?u t? `Conf`, ví d? `UserConf` và `RefreshTokenConf`.
- Namespace bám theo project và folder.

## C# và async

- Nullable reference types và implicit usings ?ang b?t.
- I/O ph?i dùng async và truy?n `CancellationToken`.
- Không block async b?ng `.Result` ho?c `.Wait()`.
- Gi? access modifier hi?n có: handler/validator/configuration có th? là `internal`.

## Domain

- Dùng private setter cho state nghi?p v?.
- Dùng factory method khi entity có invariant ho?c logic kh?i t?o.
- Không ??a EF Core, ASP.NET Core ho?c MediatR vào Domain.
- Value object dùng constructor private và static factory.

## Application

- Dùng MediatR cho use case.
- Dùng `Result`/`Result<T>` và `Error` cho k?t qu? nghi?p v?.
- Dùng FluentValidation cho input validation.
- Mapping DTO hi?n ???c vi?t th? công; không thêm AutoMapper.

## Infrastructure

- Repository implementation ch? n?m trong Infrastructure.
- EF mapping ??t trong configuration riêng.
- ??ng ký dependency trong `DependencyInjection` c?a layer t??ng ?ng.
- Không ?? API truy c?p tr?c ti?p EF Core.

## API

- Controller k? th?a `ApiController`.
- G?i command/query qua `_mediator`.
- Tr? response qua `FromResult` ho?c extension mapping hi?n có.
- Authentication m?c ??nh ??n t? base controller; dùng `[AllowAnonymous]` khi c?n.

## Validation và l?i

- Validation dùng validator t? ??ng scan b?i `AddValidatorsFromAssembly`.
- L?i có code, message và `ErrorType`.
- Không nu?t exception và không bi?n l?i h? t?ng thành l?i thành công.

## An toàn

Không commit secret, password ho?c connection string th?t vào source. `appsettings.json` hi?n ch?a thông tin nh?y c?m; ?ây là observed issue c?n x? lý riêng, không sao chép vào feature m?i.
