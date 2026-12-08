import { Skills } from './new-game';

export interface GenerateCharacterRequest {
    gameLanguage: string;
    operationId?: string;
}

export interface GeneratedCharacter {
    gameName?: string | null;
    protagonistName: string;
    protagonistDescription: string;
    protagonistRace: string;
    skills: { [Key in keyof Skills as Uncapitalize<Key>]: Skills[Key] };
    sparkCharged: boolean;
}
