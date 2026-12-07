export interface CreateBusinessRequest {
  name: string;
  description?: string | null;
  address: string;
  imageURL?: string | null;
  businessType: string; // business type id
  latitude?: number | null;
  longitude?: number | null;
}