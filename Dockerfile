FROM node:22-slim AS build
WORKDIR /app
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml tsconfig.base.json ./
COPY packages packages
COPY apps apps
RUN pnpm install --frozen-lockfile \
 && pnpm --filter "@party/server..." run build \
 && rm -rf node_modules packages/*/node_modules apps/*/node_modules \
 && pnpm install --frozen-lockfile --prod --filter "@party/server..."

FROM node:22-slim
WORKDIR /app/apps/server
COPY --from=build /app /app
RUN mkdir /data && chown node /data
USER node
ENV NODE_ENV=production VILLAGE_DB=/data/village.db BACKUP_DIR=/data/backups
VOLUME /data
EXPOSE 3000
HEALTHCHECK --interval=30s --timeout=5s CMD ["node", "-e", "fetch('http://localhost:3000/health').then((r) => process.exit(r.ok ? 0 : 1), () => process.exit(1))"]
CMD ["node", "dist/main.js"]
