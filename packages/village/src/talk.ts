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
  { id: 'rain', text: 'Rain is coming!' },
  { id: 'heat', text: 'It will get hot!' },
  { id: 'hello', text: 'Hello!' },
  { id: 'thanks', text: 'Thank you!' },
  { id: 'luck', text: 'Good luck!' },
  { id: 'well', text: 'Well done!' },
  { id: 'haha', text: 'Ha ha!' },
  { id: 'oops', text: 'Oops!' },
  { id: 'help', text: 'Help the village!' },
] as const;

/** What farmers say by themselves after doing something. */
const NOTES = [{ id: 'watered', text: 'I watered your plants, {name}!' }] as const;
const NAME = '{name}';

export interface Message {
  id: number;
  farm: string;
  line: (typeof LINES | typeof NOTES)[number]['id'];
  crop?: VillageCropId;
  /** The farm it is for, when it is for one. */
  to?: string;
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
  if (messages.some(({ farm, at, to }) => farm === farmId && !to && at > now - PAUSE_MS)) throw new RoomError('bad_state', 'Wait a moment');
  return tell(village, { farm: farmId, line: line.id, ...(aboutCrop && { crop: rawCrop as VillageCropId }), at: now });
}

/** Adds a message, and forgets the oldest one. */
export function tell(village: Village, message: Omit<Message, 'id'>): Village {
  const { id, village: counted } = nextId(village);
  return { ...counted, messages: [...messagesOf(village), { id, ...message }].slice(-KEPT) };
}

export const messagesOf = (village: Village): Message[] => village.messages ?? [];

/** The words of a message. */
export function wordsOf(village: Village, { line, crop, to }: Message): string {
  const { text } = [...LINES, ...NOTES].find(({ id }) => id === line)!;
  return text.replace(CROP, () => (crop ? villageCrop(crop).many : CROP)).replace(NAME, () => (to ? farmIn(village, to).name : NAME));
}
