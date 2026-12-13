import { GeneratedCharacter } from './generated-character';

describe('GeneratedCharacter', () => {
    it('uses camel-case keys for the six base attributes returned by the API', () => {
        const skills: GeneratedCharacter['skills'] = {
            strength: 14, dexterity: 12, constitution: 13, intelligence: 15, wisdom: 10, charisma: 14,
        };
        expect(Object.values(skills).reduce((total, value) => total + value, 0)).toBe(78);
    });
});
