# ClaimFlow web app: Angular built once, served by nginx, which also forwards /api to the API.
# Build from the repository root:
#   docker build -f Frontend/Dockerfile -t claimflow-web .

FROM node:24-alpine AS build
WORKDIR /src
COPY Frontend/package.json Frontend/package-lock.json ./
RUN npm ci
COPY Frontend/ ./
RUN npx ng build

FROM nginxinc/nginx-unprivileged:1.29-alpine
COPY Frontend/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist/Frontend/browser /usr/share/nginx/html
EXPOSE 8080
