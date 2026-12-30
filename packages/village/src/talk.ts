import { RoomError } from '@party/engine';
import { isVillageCrop, villageCrop, type VillageCropId } from './crops';
import { farmIn, nextId, type Village } from './rules';

const CROP = '{crop}';
const KEPT = 20;
const PAUSE_MS = 3000;

/** Everything a farmer can say. Nothing has to be true. */
export const LINES = [
  { id: 'bringing', text: `I'm bringing ${CROP}!` },
  { id: 'avoid', text: `Don't bring ${CROP}!` },
  { id: 'need', text: `Who has ${CROP}?` },
  { id: 'hello', text: 'Hello!' },
  { id: 'thanks', text: 'Thank you!' },
  { id: 'luck', text: 'Good luck!' },
  { id: 'well', text: 'Well done!' },
  { id: 'haha', text: 'Ha ha!' },
  { id: 'oops', text: 'Oops!' },
  { id: 'help', text: 'Help the village!' },
] as const;

export interface Message {
  id: number;
  farm: string;
  line: (typeof LINES)[number]['id'];
  crop?: VillageCropId;
  at: number;
}

/** Says one of the lines to the whole village. */
export function say(village: Village, farmId: string, rawLine: unknown, rawCrop: unknown, now: number): Village {
  farmIn(village, farmId);
  const line = LINES.find(({ id }) => id === rawLine);
  if (!line) throw new RoomError('bad_request', 'Unknown message');
  const aboutCrop = line.text.includes(CROP);
  if (aboutCrop && !isVillageCrop(rawCrop)) throw new RoomError('bad_request', 'Unknown crop');
  const messages = messagesOf(village);
  if (messages.some(({ farm, at }) => farm === farmId && at > now - PAUSE_MS)) throw new RoomError('bad_state', 'Wait a moment');
  const { id, village: counted } = nextId(village);
  const message: Message = { id, farm: farmId, line: line.id, ...(aboutCrop && { crop: rawCrop as VillageCropId }), at: now };
  return { ...counted, messages: [...messages, message].slice(-KEPT) };
}

export const messagesOf = (village: Village): Message[] => village.messages ?? [];

/** The words of a message, or of a line that waits for a crop. */
export function wordsOf({ line, crop }: Pick<Message, 'line' | 'crop'>): string {
  const { text } = LINES.find(({ id }) => id === line)!;
  return crop ? text.replace(CROP, villageCrop(crop).many) : text;
}
