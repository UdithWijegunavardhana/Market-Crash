import 'reflect-metadata';
import { NestFactory } from '@nestjs/core';
import { AppModule } from './app.module';

async function bootstrap() {
  const app = await NestFactory.create(AppModule, { cors: true });
  app.enableShutdownHooks();
  const port = Number(process.env.PORT ?? 3000);
  // 0.0.0.0 so phones on the same Wi-Fi can reach a laptop server.
  await app.listen(port, '0.0.0.0');
  console.log(`Party server listening on http://0.0.0.0:${port}`);
}

bootstrap();
