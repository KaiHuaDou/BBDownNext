# syntax=docker/dockerfile:1

# WebUI 构建阶段：产出 dist 供后端嵌入
FROM node:26-alpine AS webui
WORKDIR /src/BBDown.WebUI
RUN npm install -g pnpm@12
COPY BBDown.WebUI/package.json BBDown.WebUI/pnpm-lock.yaml BBDown.WebUI/pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile
COPY BBDown.WebUI/ ./
RUN pnpm build

# 构建阶段：Alpine AOT 镜像内原生编译 musl 静态产物（与 ci.yml 的 musl 构建步骤一致）
FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine-aot AS build
WORKDIR /src

ARG RID=linux-musl-x64

COPY . .
COPY --from=webui /src/BBDown.WebUI/dist ./BBDown.WebUI/dist

RUN apk add --no-cache protobuf grpc-plugins \
    && export PROTOBUF_PROTOC=/usr/bin/protoc \
    && export GRPC_PROTOC_PLUGIN=/usr/bin/grpc_csharp_plugin \
    && dotnet publish BBDown -f net11.0 -r "$RID" -c Release -o /out

# 运行阶段：自带 FFmpeg 用于混流；产物为静态 musl 二进制
FROM alpine:3.23
RUN apk add --no-cache ffmpeg ca-certificates
COPY --from=build /out/BBDown /usr/local/bin/BBDown
WORKDIR /downloads
EXPOSE 23333
# 以 serve 模式常驻，监听地址、输出目录与 WebUI 开关由环境变量提供
ENTRYPOINT ["BBDown", "serve"]
